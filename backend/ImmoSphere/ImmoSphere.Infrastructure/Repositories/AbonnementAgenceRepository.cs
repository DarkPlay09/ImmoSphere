using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Abonnement d'une agence (UC26, US 26.7 + UC24), lu et résilié sur le modèle existant : une souscription
/// (<c>souscription</c>) appartient à un utilisateur ; celle de l'agence est celle d'un de ses membres.
/// </summary>
public sealed class AbonnementAgenceRepository : IAbonnementAgenceRepository
{
    private readonly ApplicationDbContext _db;

    public AbonnementAgenceRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>Même définition d'une souscription active que le quota de création d'annonces (<see cref="BienRepository"/>).</summary>
    public Task<SouscriptionAgence?> FindSouscriptionActiveAsync(int agenceId, DateOnly date, CancellationToken cancellationToken) =>
        FindSouscriptionAsync(agenceId, RegleAbonnementAgence.StatutActif, StatutSouscriptionAgence.Actif, date, cancellationToken);

    /// <summary>Souscription résiliée (<c>Annulé</c>) dont la période couvre encore la date donnée.</summary>
    public Task<SouscriptionAgence?> FindSouscriptionResilieeAsync(int agenceId, DateOnly date, CancellationToken cancellationToken) =>
        FindSouscriptionAsync(agenceId, RegleAbonnementAgence.StatutAnnule, StatutSouscriptionAgence.Resilie, date, cancellationToken);

    /// <summary>Annonces publiées actives (brouillons, biens vendus/loués et archivés exclus), annonceur membre de l'agence.</summary>
    public async Task<CapacitesAgence> GetCapacitesAsync(int agenceId, CancellationToken cancellationToken)
    {
        int annoncesPubliees = await AnnoncesActivesQuotaQuery
            .AnnoncesPublieesActives(_db.Biens.AsNoTracking())
            .CountAsync(b => b.Annonceur.AgenceId == agenceId, cancellationToken);

        int agents = await AgentsAgenceQuery.Agents(_db, agenceId).AsNoTracking().CountAsync(cancellationToken);

        return new CapacitesAgence(annoncesPubliees, agents);
    }

    public async Task<IReadOnlyList<FormuleAbonnement>> GetFormulesAsync(CancellationToken cancellationToken) =>
        await _db.Abonnements
            .AsNoTracking()
            .OrderBy(a => a.Id)
            .Select(a => new FormuleAbonnement(a.Id, a.Nom, a.Duree, a.Prix))
            .ToListAsync(cancellationToken);

    public async Task<ResultatResiliationSouscription> ResilierSouscriptionActiveAsync(
        int agenceId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var cible = await SouscriptionsDeLAgence(agenceId, RegleAbonnementAgence.StatutActif, date)
            .AsNoTracking()
            .OrderByDescending(s => s.DateFin)
            .ThenByDescending(s => s.Id)
            .Select(s => new { s.Id, s.StatutSouscriptionId })
            .FirstOrDefaultAsync(cancellationToken);

        if (cible is null)
        {
            bool dejaResiliee = await SouscriptionsDeLAgence(agenceId, RegleAbonnementAgence.StatutAnnule, date)
                .AsNoTracking()
                .AnyAsync(cancellationToken);
            return dejaResiliee
                ? ResultatResiliationSouscription.DejaResiliee
                : ResultatResiliationSouscription.AucuneSouscriptionActive;
        }

        int statutAnnuleId = await _db.StatutsSouscription
            .AsNoTracking()
            .Where(st => st.Libelle == RegleAbonnementAgence.StatutAnnule)
            .Select(st => st.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (statutAnnuleId == 0)
        {
            throw new InvalidOperationException($"Le statut de souscription « {RegleAbonnementAgence.StatutAnnule} » est introuvable.");
        }

        bool modifiee = await MarquerAnnuleeSiActiveAsync(
            cible.Id,
            cible.StatutSouscriptionId!.Value,
            statutAnnuleId,
            cancellationToken);

        return modifiee
            ? ResultatResiliationSouscription.Resiliee
            : ResultatResiliationSouscription.DejaResiliee;
    }

    public Task<FormuleAbonnement?> FindFormuleAsync(int formuleId, CancellationToken cancellationToken) =>
        _db.Abonnements
            .AsNoTracking()
            .Where(a => a.Id == formuleId)
            .Select(a => new FormuleAbonnement(a.Id, a.Nom, a.Duree, a.Prix))
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>
    /// En base relationnelle, la ligne de l'agence est verrouillée jusqu'à la fin de la transaction : une souscription
    /// simultanée pour la même agence attend, puis voit la souscription créée et renonce.
    /// </summary>
    public async Task<bool> CreerSouscriptionSiAucuneActiveAsync(NouvelleSouscription souscription, CancellationToken cancellationToken)
    {
        if (!_db.Database.IsRelational())
        {
            return await CreerSiAucuneActiveAsync(souscription, cancellationToken);
        }

        await using var transaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        // Mise à jour neutre : elle pose un verrou d'écriture sur la ligne de l'agence.
        await _db.Agences
            .Where(a => a.Id == souscription.AgenceId)
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.Nom, a => a.Nom), cancellationToken);

        bool creee = await CreerSiAucuneActiveAsync(souscription, cancellationToken);
        if (creee && transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return creee;
    }

    public Task<SouscriptionARenouveler?> FindSouscriptionARenouvelerAsync(int agenceId, DateOnly date, CancellationToken cancellationToken) =>
        SouscriptionsDeLAgence(agenceId, RegleAbonnementAgence.StatutActif, date)
            .AsNoTracking()
            .OrderByDescending(s => s.DateFin)
            .ThenByDescending(s => s.Id)
            .Select(s => new SouscriptionARenouveler(
                s.Id,
                new FormuleAbonnement(s.Abonnement!.Id, s.Abonnement.Nom, s.Abonnement.Duree, s.Abonnement.Prix),
                s.DateFin))
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>
    /// Mise à jour conditionnelle atomique : seule une souscription encore active et dont la date de fin
    /// n'a pas changé est prolongée (un seul gagnant en cas d'appels concurrents).
    /// </summary>
    public async Task<bool> ProlongerSouscriptionAsync(
        int souscriptionId,
        DateOnly dateFinLue,
        DateOnly nouvelleDateFin,
        CancellationToken cancellationToken)
    {
        var cible = _db.Souscriptions.Where(s => s.Id == souscriptionId
            && s.DateFin == dateFinLue
            && s.StatutSouscription != null
            && s.StatutSouscription.Libelle == RegleAbonnementAgence.StatutActif);

        if (_db.Database.IsRelational())
        {
            int modifiees = await cible.ExecuteUpdateAsync(
                set => set.SetProperty(s => s.DateFin, nouvelleDateFin),
                cancellationToken);
            return modifiees == 1;
        }

        var entity = await cible.SingleOrDefaultAsync(cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.DateFin = nouvelleDateFin;
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>Crée la souscription « Actif » du gestionnaire, sauf si une souscription active couvre déjà sa date de début.</summary>
    private async Task<bool> CreerSiAucuneActiveAsync(NouvelleSouscription souscription, CancellationToken cancellationToken)
    {
        bool dejaActive = await SouscriptionsDeLAgence(souscription.AgenceId, RegleAbonnementAgence.StatutActif, souscription.DateDebut)
            .AnyAsync(cancellationToken);
        if (dejaActive)
        {
            return false;
        }

        int utilisateurId = await _db.Utilisateurs
            .Where(u => u.IdentityUserId == souscription.IdentityUserId && u.AgenceId == souscription.AgenceId)
            .Select(u => u.Id)
            .SingleAsync(cancellationToken);
        int statutActifId = await _db.StatutsSouscription
            .Where(st => st.Libelle == RegleAbonnementAgence.StatutActif)
            .Select(st => st.Id)
            .SingleAsync(cancellationToken);

        _db.Souscriptions.Add(new SouscriptionEntity
        {
            UtilisateurId = utilisateurId,
            AbonnementId = souscription.FormuleId,
            StatutSouscriptionId = statutActifId,
            DateDebut = souscription.DateDebut,
            DateFin = souscription.DateFin,
        });
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private Task<SouscriptionAgence?> FindSouscriptionAsync(
        int agenceId,
        string libelleStatut,
        StatutSouscriptionAgence statut,
        DateOnly date,
        CancellationToken cancellationToken) =>
        SouscriptionsDeLAgence(agenceId, libelleStatut, date)
            .AsNoTracking()
            .OrderByDescending(s => s.DateFin)
            .ThenByDescending(s => s.Id)
            .Select(s => new SouscriptionAgence(
                s.Abonnement!.Nom,
                s.Abonnement.Duree,
                s.DateDebut,
                s.DateFin,
                statut,
                s.AbonnementId))
            .FirstOrDefaultAsync(cancellationToken);

    private IQueryable<SouscriptionEntity> SouscriptionsDeLAgence(int agenceId, string libelleStatut, DateOnly date) =>
        _db.Souscriptions.Where(s => s.Utilisateur != null
            && s.Utilisateur.AgenceId == agenceId
            && s.StatutSouscription != null
            && s.StatutSouscription.Libelle == libelleStatut
            && (s.DateDebut == null || s.DateDebut <= date)
            && (s.DateFin == null || s.DateFin >= date)
            && s.Abonnement != null);

    /// <summary>
    /// Mise à jour conditionnelle atomique en base relationnelle (un seul gagnant en cas d'appels concurrents),
    /// avec équivalent en mémoire pour les tests unitaires EF InMemory.
    /// </summary>
    private async Task<bool> MarquerAnnuleeSiActiveAsync(
        int souscriptionId,
        int statutActifId,
        int statutAnnuleId,
        CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            int modifies = await _db.Souscriptions
                .Where(s => s.Id == souscriptionId && s.StatutSouscriptionId == statutActifId)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.StatutSouscriptionId, statutAnnuleId), cancellationToken);
            return modifies == 1;
        }

        var entity = await _db.Souscriptions
            .SingleOrDefaultAsync(s => s.Id == souscriptionId && s.StatutSouscriptionId == statutActifId, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.StatutSouscriptionId = statutAnnuleId;
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
