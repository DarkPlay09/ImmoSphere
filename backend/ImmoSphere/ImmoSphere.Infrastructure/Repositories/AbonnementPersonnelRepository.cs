using ImmoSphere.Domain.Core.Abonnement;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Persistance de l'abonnement personnel d'un particulier et lecture unifiée de l'abonnement actif d'un compte
/// (agence ou particulier) sur la table existante <c>souscription</c> (sans migration).
/// </summary>
public sealed class AbonnementPersonnelRepository : IAbonnementPersonnelRepository
{
    private readonly ApplicationDbContext _db;

    public AbonnementPersonnelRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<CompteAbonnement?> FindCompteAsync(string identityUserId, CancellationToken cancellationToken)
    {
        var utilisateur = await _db.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => new { u.Id, u.AgenceId })
            .SingleOrDefaultAsync(cancellationToken);

        if (utilisateur is null)
        {
            return null;
        }

        bool estGestionnaire = utilisateur.AgenceId is not null
            && await (
                from userRole in _db.UserRoles.AsNoTracking()
                join role in _db.Roles.AsNoTracking() on userRole.RoleId equals role.Id
                where userRole.UserId == identityUserId && role.Name == RoleNames.AgentGestionnaire
                select userRole.RoleId
            ).AnyAsync(cancellationToken);

        return new CompteAbonnement(utilisateur.Id, utilisateur.AgenceId, estGestionnaire);
    }

    public Task<SouscriptionAgence?> FindSouscriptionActivePourCompteAsync(
        CompteAbonnement compte,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        IQueryable<SouscriptionEntity> query = compte.AgenceId is int agenceId
            ? _db.Souscriptions.Where(s => s.Utilisateur != null && s.Utilisateur.AgenceId == agenceId)
            : _db.Souscriptions.Where(s => s.UtilisateurId == compte.UtilisateurId);

        return FiltrerSouscriptions(query, RegleAbonnementAgence.StatutActif, date)
            .AsNoTracking()
            .OrderByDescending(s => s.DateFin)
            .ThenByDescending(s => s.Id)
            .Select(s => new SouscriptionAgence(
                s.Abonnement!.Nom,
                s.Abonnement.Duree,
                s.DateDebut,
                s.DateFin,
                StatutSouscriptionAgence.Actif,
                s.AbonnementId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<SouscriptionAgence?> FindSouscriptionActiveUtilisateurAsync(
        int utilisateurId,
        DateOnly date,
        CancellationToken cancellationToken) =>
        FindSouscriptionUtilisateurAsync(
            utilisateurId,
            RegleAbonnementAgence.StatutActif,
            StatutSouscriptionAgence.Actif,
            date,
            cancellationToken);

    public Task<SouscriptionAgence?> FindSouscriptionResilieeUtilisateurAsync(
        int utilisateurId,
        DateOnly date,
        CancellationToken cancellationToken) =>
        FindSouscriptionUtilisateurAsync(
            utilisateurId,
            RegleAbonnementAgence.StatutAnnule,
            StatutSouscriptionAgence.Resilie,
            date,
            cancellationToken);

    public Task<int> CountAnnoncesPublieesActivesUtilisateurAsync(int utilisateurId, CancellationToken cancellationToken) =>
        AnnoncesActivesQuotaQuery
            .AnnoncesPublieesActives(_db.Biens.AsNoTracking())
            .CountAsync(b => b.AnnonceurId == utilisateurId, cancellationToken);

    public async Task<IReadOnlyList<FormuleAbonnement>> GetFormulesAsync(CancellationToken cancellationToken) =>
        await _db.Abonnements
            .AsNoTracking()
            .OrderBy(a => a.Id)
            .Select(a => new FormuleAbonnement(a.Id, a.Nom, a.Duree, a.Prix))
            .ToListAsync(cancellationToken);

    public Task<FormuleAbonnement?> FindFormuleAsync(int formuleId, CancellationToken cancellationToken) =>
        _db.Abonnements
            .AsNoTracking()
            .Where(a => a.Id == formuleId)
            .Select(a => new FormuleAbonnement(a.Id, a.Nom, a.Duree, a.Prix))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> CreerSouscriptionSiAucuneActiveAsync(
        NouvelleSouscriptionPersonnelle souscription,
        CancellationToken cancellationToken)
    {
        if (!_db.Database.IsRelational())
        {
            return await CreerSiAucuneActiveAsync(souscription, cancellationToken);
        }

        await using var transaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        await _db.Utilisateurs
            .Where(u => u.Id == souscription.UtilisateurId)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.Nom, u => u.Nom), cancellationToken);

        bool creee = await CreerSiAucuneActiveAsync(souscription, cancellationToken);
        if (creee && transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return creee;
    }

    public async Task<ResultatResiliationSouscription> ResilierSouscriptionActiveAsync(
        int utilisateurId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var cible = await SouscriptionsUtilisateur(utilisateurId, RegleAbonnementAgence.StatutActif, date)
            .AsNoTracking()
            .OrderByDescending(s => s.DateFin)
            .ThenByDescending(s => s.Id)
            .Select(s => new { s.Id, s.StatutSouscriptionId })
            .FirstOrDefaultAsync(cancellationToken);

        if (cible is null)
        {
            bool dejaResiliee = await SouscriptionsUtilisateur(utilisateurId, RegleAbonnementAgence.StatutAnnule, date)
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

    public Task<SouscriptionARenouveler?> FindSouscriptionARenouvelerAsync(
        int utilisateurId,
        DateOnly date,
        CancellationToken cancellationToken) =>
        SouscriptionsUtilisateur(utilisateurId, RegleAbonnementAgence.StatutActif, date)
            .AsNoTracking()
            .OrderByDescending(s => s.DateFin)
            .ThenByDescending(s => s.Id)
            .Select(s => new SouscriptionARenouveler(
                s.Id,
                new FormuleAbonnement(s.Abonnement!.Id, s.Abonnement.Nom, s.Abonnement.Duree, s.Abonnement.Prix),
                s.DateFin))
            .FirstOrDefaultAsync(cancellationToken);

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

    private async Task<bool> CreerSiAucuneActiveAsync(
        NouvelleSouscriptionPersonnelle souscription,
        CancellationToken cancellationToken)
    {
        bool dejaActive = await SouscriptionsUtilisateur(
                souscription.UtilisateurId,
                RegleAbonnementAgence.StatutActif,
                souscription.DateDebut)
            .AnyAsync(cancellationToken);
        if (dejaActive)
        {
            return false;
        }

        int statutActifId = await _db.StatutsSouscription
            .Where(st => st.Libelle == RegleAbonnementAgence.StatutActif)
            .Select(st => st.Id)
            .SingleAsync(cancellationToken);

        _db.Souscriptions.Add(new SouscriptionEntity
        {
            UtilisateurId = souscription.UtilisateurId,
            AbonnementId = souscription.FormuleId,
            StatutSouscriptionId = statutActifId,
            DateDebut = souscription.DateDebut,
            DateFin = souscription.DateFin,
        });
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private Task<SouscriptionAgence?> FindSouscriptionUtilisateurAsync(
        int utilisateurId,
        string libelleStatut,
        StatutSouscriptionAgence statut,
        DateOnly date,
        CancellationToken cancellationToken) =>
        SouscriptionsUtilisateur(utilisateurId, libelleStatut, date)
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

    private IQueryable<SouscriptionEntity> SouscriptionsUtilisateur(int utilisateurId, string libelleStatut, DateOnly date) =>
        FiltrerSouscriptions(_db.Souscriptions.Where(s => s.UtilisateurId == utilisateurId), libelleStatut, date);

    private static IQueryable<SouscriptionEntity> FiltrerSouscriptions(
        IQueryable<SouscriptionEntity> source,
        string libelleStatut,
        DateOnly date) =>
        source.Where(s => s.StatutSouscription != null
            && s.StatutSouscription.Libelle == libelleStatut
            && (s.DateDebut == null || s.DateDebut <= date)
            && (s.DateFin == null || s.DateFin >= date)
            && s.Abonnement != null);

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
