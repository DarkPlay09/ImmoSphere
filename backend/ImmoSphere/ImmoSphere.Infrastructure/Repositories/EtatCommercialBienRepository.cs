using System.Data;
using System.Globalization;
using System.Net;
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

        if (bien.AnnonceurId != utilisateurId
            && !await DroitsBienQuery.PeutGererBienAsync(context, identityUserId, bien.AnnonceurId, cancellationToken))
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

        if (bien.AnnonceurId != utilisateurId
            && !await DroitsBienQuery.PeutGererBienAsync(context, identityUserId, bien.AnnonceurId, cancellationToken))
        {
            return new ResultatChangementEtatBien(StatutChangementEtatBien.Interdit);
        }
        
        await context.Entry(bien)
            .Reference(b => b.EtatVente)
            .LoadAsync(cancellationToken);

        // Un bien vendu d'une agence ne peut être remis en vente que par le gestionnaire (KAN-436).
        if (bien.EtatVente?.Libelle == EtatsCommerciauxBien.Vendu
            && await DroitsBienQuery.EstBienAgenceHorsGestionnaireAsync(context, identityUserId, bien.AnnonceurId, cancellationToken))
        {
            return new ResultatChangementEtatBien(StatutChangementEtatBien.Interdit);
        }
        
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

        var nombreRendezVousAnnules = 0;
        var nombreDisponibilitesRetirees = 0;

        if (ReglesEtatCommercialBien.NecessiteAnnulationRendezVous(nouvelEtat))
        {
            var cloture = await CloturerVisitesAsync(
                bien, utilisateurId.Value, nouvelEtat, maintenantUtc,
                cancellationToken);

            if (cloture is null)
            {
                return new ResultatChangementEtatBien(
                    StatutChangementEtatBien.ClotureIncoherente);
            }

            (nombreRendezVousAnnules, nombreDisponibilitesRetirees) = cloture.Value;
        }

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
            resume,
            nombreRendezVousAnnules,
            nombreDisponibilitesRetirees);
    }
    
    public async Task<IReadOnlyList<MesBiensEtatCommercialResume>> ListerMesBiensAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        var biens = await context.Biens
            .AsNoTracking()
            .Where(b => b.Annonceur.IdentityUserId == identityUserId)
            .OrderByDescending(b => b.DatePublication)
            .ThenByDescending(b => b.Id)
            .Select(b => new
            {
                b.Id,
                b.Titre,
                b.Prix,
                b.Localite,
                TypeTransaction = b.TypeTransaction.Libelle,
                b.StatutPublication,
                EtatVente = b.EtatVente != null
                    ? b.EtatVente.Libelle
                    : null,
                b.DateFinOption,
                ImagePrincipale = b.Images
                    .OrderBy(image => image.Ordre)
                    .ThenBy(image => image.Id)
                    .Select(image => image.Chemin)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        return biens
            .Select(b => new MesBiensEtatCommercialResume(
                b.Id,
                b.Titre ?? string.Empty,
                b.Prix,
                b.Localite,
                b.TypeTransaction,
                b.StatutPublication.ToString(),
                EtatsCommerciauxBien.Normaliser(b.EtatVente),
                b.DateFinOption,
                b.ImagePrincipale))
            .ToArray();
    }
    
    private async Task<(int Annules, int Retires)?> CloturerVisitesAsync(
        BienEntity bien,
        int auteurId,
        string nouvelEtat,
        DateTime maintenantUtc,
        CancellationToken cancellationToken)
    {
        var statutAnnule = await context.StatutsRendezVous
            .SingleOrDefaultAsync(s => s.Libelle == StatutsRendezVous.Annule,
                cancellationToken);
        var statuts = await context.StatutsDisponibilite
            .Where(s => s.Libelle == StatutsDisponibilite.Libre
                || s.Libelle == StatutsDisponibilite.Reserve
                || s.Libelle == StatutsDisponibilite.Retire)
            .ToDictionaryAsync(s => s.Libelle, s => s.Id, cancellationToken);

        if (statutAnnule is null
            || !statuts.TryGetValue(StatutsDisponibilite.Libre, out var libreId)
            || !statuts.TryGetValue(StatutsDisponibilite.Reserve, out var reserveId)
            || !statuts.TryGetValue(StatutsDisponibilite.Retire, out var retireId))
        {
            return null;
        }

        var actifs = await context.RendezVous
            .Include(r => r.StatutRendezVous)
            .Where(r => r.BienId == bien.Id
                && r.StatutRendezVous != null
                && (r.StatutRendezVous.Libelle == StatutsRendezVous.Propose
                    || r.StatutRendezVous.Libelle == StatutsRendezVous.Accepte))
            .ToListAsync(cancellationToken);

        var aAnnuler = actifs.Where(r => r.DateHeure > maintenantUtc).ToList();
        var idsAnnules = aAnnuler.Select(r => r.Id).ToHashSet();

        if (aAnnuler.Any(r => r.ProposeParId is null))
        {
            return null;
        }

        var demandes = await context.DemandesModificationRendezVous
            .Where(d => context.RendezVous.Any(r => r.Id == d.RendezVousId && r.BienId == bien.Id)
                && d.Statut == StatutDemandeModificationRendezVous.EnAttente)
            .ToListAsync(cancellationToken);

        if (demandes.Any(d => !idsAnnules.Contains(d.RendezVousId)
                && d.ExpireLeUtc > maintenantUtc))
        {
            return null;
        }

        var creneaux = await context.Disponibilites
            .FromSqlInterpolated($"""
                SELECT * FROM disponibilite
                WHERE id_bien = {bien.Id}
                ORDER BY id_disponibilite
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);

        var parId = creneaux.ToDictionary(c => c.Id);
        var liberes = new HashSet<int>();
        var conserves = actifs.Where(r => !idsAnnules.Contains(r.Id))
            .Where(r => r.DisponibiliteId.HasValue)
            .Select(r => r.DisponibiliteId!.Value)
            .ToHashSet();

        foreach (var rendezVous in aAnnuler)
        {
            if (rendezVous.DisponibiliteId is int id && !liberes.Add(id))
            {
                return null;
            }
        }

        foreach (var demande in demandes)
        {
            if (!liberes.Add(demande.NouvelleDisponibiliteId))
            {
                return null;
            }
        }

        if (liberes.Overlaps(conserves)
            || liberes.Any(id => !parId.TryGetValue(id, out var creneau)
                || creneau.StatutDisponibiliteId != reserveId))
        {
            return null;
        }

        if (liberes.Count > 0)
        {
            var idsLiberes = liberes.ToArray();
            var autresRendezVous = await context.RendezVous.AnyAsync(r =>
                r.BienId != bien.Id && r.DisponibiliteId.HasValue
                && idsLiberes.Contains(r.DisponibiliteId.Value)
                && r.StatutRendezVous != null
                && (r.StatutRendezVous.Libelle == StatutsRendezVous.Propose
                    || r.StatutRendezVous.Libelle == StatutsRendezVous.Accepte),
                cancellationToken);
            var idsDemandes = demandes.Select(d => d.Id).ToArray();
            var autresDemandes = await context.DemandesModificationRendezVous.AnyAsync(d =>
                idsLiberes.Contains(d.NouvelleDisponibiliteId)
                && d.Statut == StatutDemandeModificationRendezVous.EnAttente
                && !idsDemandes.Contains(d.Id), cancellationToken);

            if (autresRendezVous || autresDemandes)
            {
                return null;
            }
        }

        var futurs = creneaux.Where(c =>
        {
            var debutUtc = HorairesVisite.ConvertirEnUtc(c.Date, c.Heure);
            return debutUtc.HasValue
                ? debutUtc.Value > maintenantUtc
                : c.Date >= HorairesVisite.GetDateLocale(new DateTimeOffset(maintenantUtc));
        }).ToList();

        if (futurs.Any(c => conserves.Contains(c.Id)
            || (c.StatutDisponibiliteId != libreId
                && c.StatutDisponibiliteId != retireId
                && !liberes.Contains(c.Id))))
        {
            return null;
        }

        var motif = nouvelEtat == EtatsCommerciauxBien.Vendu
            ? "Le bien a été vendu."
            : "Le bien a été loué.";

        foreach (var rendezVous in aAnnuler)
        {
            rendezVous.StatutRendezVousId = statutAnnule.Id;
            rendezVous.StatutRendezVous = statutAnnule;
            rendezVous.AnnuleLeUtc = maintenantUtc;
            rendezVous.AnnuleParId = auteurId;
            rendezVous.MotifAnnulation = motif;

            AjouterNotificationCloture(bien, rendezVous.Id,
                rendezVous.ProposeParId, "Rendez-vous annulé",
                $"Votre visite du {FormaterDateLocale(rendezVous.DateHeure)} a été annulée. {motif} Vous ne devez plus vous présenter à cette visite.",
                maintenantUtc);
        }

        foreach (var demande in demandes)
        {
            var annulation = idsAnnules.Contains(demande.RendezVousId);
            demande.Statut = annulation
                ? StatutDemandeModificationRendezVous.Annulee
                : StatutDemandeModificationRendezVous.Expiree;
            demande.TraiteeLeUtc = maintenantUtc;

            if (!annulation)
            {
                AjouterNotificationCloture(bien, demande.RendezVousId,
                    demande.InitiateurId, "Proposition de modification expirée",
                    "Votre proposition de modification a expiré. Le nouveau créneau n'est plus réservé.",
                    maintenantUtc);
            }
        }

        foreach (var id in liberes)
        {
            parId[id].StatutDisponibiliteId = libreId;
        }

        var nombreRetires = 0;
        foreach (var creneau in futurs)
        {
            if (creneau.StatutDisponibiliteId == retireId)
            {
                continue;
            }

            creneau.StatutDisponibiliteId = retireId;
            nombreRetires++;
        }

        return (aAnnuler.Count, nombreRetires);
    }

    private static string FormaterDateLocale(DateTime dateUtc)
    {
        var locale = TimeZoneInfo.ConvertTimeFromUtc(dateUtc,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels"));
        return locale.ToString("dd/MM/yyyy 'à' HH:mm",
            CultureInfo.GetCultureInfo("fr-BE"));
    }

    private void AjouterNotificationCloture(
        BienEntity bien,
        int rendezVousId,
        int? destinataireId,
        string sujet,
        string message,
        DateTime maintenantUtc)
    {
        var titre = WebUtility.HtmlEncode(bien.Titre ?? "Bien immobilier");
        var contenu = WebUtility.HtmlEncode(message);
        var objet = WebUtility.HtmlEncode(sujet);

        context.NotificationsRendezVous.Add(new NotificationRendezVousEntity
        {
            RendezVousId = rendezVousId,
            DestinataireId = destinataireId,
            Sujet = $"ImmoSphere - {sujet}",
            Contenu = $"""
                <div style="font-family:Arial,sans-serif;max-width:560px;margin:auto;color:#1b1b20;">
                    <div style="background:#521453;color:white;padding:24px;"><h1>ImmoSphere</h1></div>
                    <div style="padding:24px;background:#f5f2f9;">
                        <h2>{objet}</h2>
                        <p>Bonjour,</p>
                        <p><strong>{titre}</strong> — Rendez-vous n°{rendezVousId}</p>
                        <p>{contenu}</p>
                        <p>À bientôt,<br>L'équipe ImmoSphere</p>
                    </div>
                </div>
                """,
            CreeLeUtc = maintenantUtc,
            ProchaineTentativeUtc = maintenantUtc
        });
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
