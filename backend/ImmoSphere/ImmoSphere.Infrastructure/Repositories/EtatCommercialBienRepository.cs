using System.Data;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public sealed class EtatCommercialBienRepository(
    ApplicationDbContext context,
    TimeProvider timeProvider) : IEtatCommercialBienRepository
{
    public async Task<ResultatChangementEtatBien> ConsulterAsync(string identityUserId, int bienId,
        CancellationToken cancellationToken = default)
    {
        var utilisateurId = await FindUtilisateurIdAsync(identityUserId, cancellationToken);

        if (utilisateurId is null)
        {
            return new ResultatChangementEtatBien(StatutChangementEtatBien.UtilisateurIntrouvable);
        }
        
        var bien = await context.Biens
            .AsNoTracking()
            .Include(b => b.EtatVente)
            .Include(b => b.TypeTransaction)
            .SingleOrDefaultAsync(b => b.Id == bienId, cancellationToken);

        if (bien is null)
        {
            return new ResultatChangementEtatBien(StatutChangementEtatBien.Introuvable);
        }

        if (bien.AnnonceurId != utilisateurId)
        {
            return new ResultatChangementEtatBien(StatutChangementEtatBien.Interdit);
        }

        if (!EstAnnonceEligible(bien))
        {
            return new ResultatChangementEtatBien(StatutChangementEtatBien.AnnonceNonEligible);
        }
        
        var resume = await ConstruireResumeAsync(bien, cancellationToken);
        
        return new ResultatChangementEtatBien(StatutChangementEtatBien.Consulte, resume);
    }

    public async Task<ResultatChangementEtatBien> ModifierAsync(
        string identityUserId,
        int bienId,
        string nouvelEtat,
        DateOnly? dateFinOption,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        
        var utilisateurId = await FindUtilisateurIdAsync(identityUserId, cancellationToken);

        if (utilisateurId is null)
        {
            return new ResultatChangementEtatBien(StatutChangementEtatBien.UtilisateurIntrouvable);
        }
        
        var biens = await context.Biens
            .FromSqlInterpolated(
                $"""
                 SELECT *
                 FROM bien
                 WHERE id_bien = {bienId}
                 FOR UPDATE
                 """)
            .ToListAsync(cancellationToken);

        var bien = biens.SingleOrDefault();

        if (bien is null)
        {
            return new ResultatChangementEtatBien(StatutChangementEtatBien.Introuvable);
        }

        if (bien.AnnonceurId != utilisateurId)
        {
            return new ResultatChangementEtatBien(StatutChangementEtatBien.Interdit);
        }
        
        await context.Entry(bien)
            .Reference(b => b.EtatVente)
            .LoadAsync(cancellationToken);
        
        await context.Entry(bien)
            .Reference(b => b.TypeTransaction)
            .LoadAsync(cancellationToken);
        
        if (!EstAnnonceEligible(bien))
        {
            return new ResultatChangementEtatBien(
                StatutChangementEtatBien.AnnonceNonEligible);
        }

        var maintenant = timeProvider.GetUtcNow();

        var aujourdHui =
            HorairesVisite.GetDateLocale(maintenant);

        var validation =
            ReglesEtatCommercialBien.VerifierChangement(
                bien.TypeTransaction?.Libelle,
                bien.EtatVente?.Libelle,
                nouvelEtat,
                dateFinOption,
                aujourdHui);

        if (validation != StatutChangementEtatBien.Autorise)
        {
            return new ResultatChangementEtatBien(
                validation);
        }

        if (ReglesEtatCommercialBien
            .NecessiteAnnulationRendezVous(nouvelEtat))
        {
            return new ResultatChangementEtatBien(
                StatutChangementEtatBien.ClotureNonDisponible);
        }

        var etatReference = await context.EtatsVente
            .SingleOrDefaultAsync(
                e => e.Libelle == nouvelEtat,
                cancellationToken);

        if (etatReference is null)
        {
            return new ResultatChangementEtatBien(
                StatutChangementEtatBien.EtatReferenceIntrouvable);
        }

        var ancienEtat =
            EtatsCommerciauxBien.Normaliser(
                bien.EtatVente?.Libelle)
            ?? bien.EtatVente?.Libelle;

        var ancienneDateFinOption = bien.DateFinOption;

        var nouvelleDateFinOption =
            nouvelEtat == EtatsCommerciauxBien.SousOption
                ? dateFinOption
                : null;

        var maintenantUtc = maintenant.UtcDateTime;

        bien.EtatVenteId = etatReference.Id;
        bien.EtatVente = etatReference;

        bien.DateFinOption = nouvelleDateFinOption;

        bien.EtatCommercialModifieLeUtc =
            maintenantUtc;

        context.HistoriquesEtatsCommerciauxBiens.Add(
            new HistoriqueEtatCommercialBienEntity
            {
                BienId = bien.Id,
                AuteurId = utilisateurId.Value,
                AncienEtat = ancienEtat,
                NouvelEtat = nouvelEtat,
                AncienneDateFinOption = ancienneDateFinOption,
                NouvelleDateFinOption = nouvelleDateFinOption,
                ModifieLeUtc = maintenantUtc
            });

        await context.SaveChangesAsync(cancellationToken);

        var resume = await ConstruireResumeAsync(
            bien,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new ResultatChangementEtatBien(
            StatutChangementEtatBien.Modifie,
            resume);
    }
    
    private async Task<int?> FindUtilisateurIdAsync(string identityUserId, CancellationToken cancellationToken)
    {
        return await context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => (int?)u.Id)
            .SingleOrDefaultAsync(cancellationToken);
    }

    private static bool EstAnnonceEligible(BienEntity bien)
    {
        return (bien.StatutPublication is StatutAnnonce.Publiee
                or StatutAnnonce.Retiree)
               && bien.EtatVente?.Libelle != "Archivé";
    }

    private async Task<EtatCommercialBienResume> ConstruireResumeAsync(BienEntity bien,
        CancellationToken cancellationToken)
    {
        var maintenantUtc = timeProvider.GetUtcNow().UtcDateTime;

        var nombreRendezVousAVenir = await context.RendezVous
            .AsNoTracking()
            .CountAsync(
                r => r.BienId == bien.Id
                     && r.DateHeure > maintenantUtc
                     && r.StatutRendezVous != null
                     && (
                         r.StatutRendezVous.Libelle == StatutsRendezVous.Propose
                         || r.StatutRendezVous.Libelle == StatutsRendezVous.Accepte),
                cancellationToken);

        var typeTransaction = bien.TypeTransaction?.Libelle;

        return new EtatCommercialBienResume(
            bien.Id,
            bien.Titre ?? string.Empty,
            typeTransaction,
            EtatsCommerciauxBien.Normaliser(bien.EtatVente?.Libelle),
            bien.DateFinOption,
            bien.EtatCommercialModifieLeUtc,
            ReglesEtatCommercialBien.ObtenirEtatsAutorises(typeTransaction),
            nombreRendezVousAVenir);
    }
}