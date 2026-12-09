using System.Data;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using static ImmoSphere.Infrastructure.Repositories.ModerationUtilisateursQueryHelper;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>Accès aux données pour la modération des utilisateurs (UC 32). Lecture AsNoTracking, pagination côté base.</summary>
public sealed class ModerationUtilisateursRepository : IModerationUtilisateursRepository
{
    private readonly ApplicationDbContext _db;

    public ModerationUtilisateursRepository(ApplicationDbContext db) => _db = db;

    public async Task<PageUtilisateursAdmin> ListAsync(
        RechercheUtilisateursAdmin recherche,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        DateTime now = nowUtc.UtcDateTime;
        var baseQuery = ConstruireProjectionListe(now);

        var compteurs = await CalculerCompteursAsync(baseQuery, cancellationToken);
        var filtree = AppliquerFiltres(baseQuery, recherche);
        int total = await filtree.CountAsync(cancellationToken);
        int totalPages = total == 0 ? 1 : (int)Math.Ceiling(total / (double)recherche.TaillePage);
        int skip = (recherche.Page - 1) * recherche.TaillePage;

        var lignes = await AppliquerTri(filtree, recherche.Tri)
            .Skip(skip)
            .Take(recherche.TaillePage)
            .ToListAsync(cancellationToken);

        return new PageUtilisateursAdmin(
            lignes.Select(ToResume).ToList(),
            total,
            recherche.Page,
            recherche.TaillePage,
            totalPages,
            compteurs);
    }

    public async Task<UtilisateurAdminDetail?> GetDetailAsync(
        int utilisateurId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        DateTime now = nowUtc.UtcDateTime;
        var user = await _db.Utilisateurs.AsNoTracking()
            .Where(u => u.Id == utilisateurId)
            .Select(u => new
            {
                u.Id, u.IdentityUserId, u.Prenom, u.Nom,
                Email = u.IdentityUser.Email ?? string.Empty,
                Telephone = u.Telephone ?? u.IdentityUser.PhoneNumber,
                AgenceNom = u.Agence != null ? u.Agence.Nom : null,
                u.AgenceId, u.DateInscription,
                ACreeAnnonces = u.AnnoncesGerees.Any(),
                EstNotaireVerifie = _db.Notaries.Any(n => n.UserId == u.Id && n.IsVerified),
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null) return null;

        var roles = await RolesDuCompteAsync(user.IdentityUserId, cancellationToken);
        var signalements = await _db.SignalementsUtilisateurs.AsNoTracking()
            .Where(s => s.UtilisateurSignaleId == utilisateurId)
            .OrderByDescending(s => s.DateSignalement)
            .Select(s => new SignalementUtilisateur(
                s.Id, s.Motif, s.Commentaire, ToUtcOffset(s.DateSignalement), s.Statut))
            .ToListAsync(cancellationToken);

        var avertissements = await _db.AvertissementsUtilisateurs.AsNoTracking()
            .Where(a => a.UtilisateurId == utilisateurId)
            .OrderByDescending(a => a.DateEnvoiUtc)
            .Select(a => new AvertissementUtilisateur(a.Id, a.Message, ToUtcOffset(a.DateEnvoiUtc)))
            .ToListAsync(cancellationToken);

        var suspensions = await _db.SuspensionsUtilisateurs.AsNoTracking()
            .Where(s => s.UtilisateurId == utilisateurId)
            .OrderByDescending(s => s.DateDebutUtc)
            .ToListAsync(cancellationToken);

        var activeEntity = suspensions.FirstOrDefault(s =>
            s.DateLeveeUtc == null && (s.DateFinUtc == null || s.DateFinUtc > now));
        var active = activeEntity is null ? null : ToSuspensionActive(activeEntity);

        var historique = suspensions.Select(s => new HistoriqueSuspension(
            s.Id, ParseTypeSuspension(s.Type), s.Motif, ToUtcOffset(s.DateDebutUtc),
            s.DateFinUtc.HasValue ? ToUtcOffset(s.DateFinUtc.Value) : null,
            s.DateLeveeUtc.HasValue ? ToUtcOffset(s.DateLeveeUtc.Value) : null)).ToList();

        bool estAdmin = roles.Contains(RoleNames.Administrateur);
        bool estAgent = roles.Contains(RoleNames.AgentGestionnaire) || roles.Contains(RoleNames.AgentImmobilier);
        bool estNotaire = roles.Contains(RoleNames.Notaire);
        var typeCompte = ResoudreTypeCompte(estAdmin, estNotaire, estAgent, roles.Contains(RoleNames.ProprietaireParticulier), user.ACreeAnnonces);

        return new UtilisateurAdminDetail(
            user.Id, user.Prenom, user.Nom, user.Email, user.Telephone, typeCompte, roles,
            estAdmin, user.EstNotaireVerifie || (estAgent && user.AgenceId.HasValue),
            user.AgenceNom, user.DateInscription.HasValue ? ToUtcOffset(user.DateInscription.Value) : null,
            ResoudreStatutCompte(active?.Type), active, signalements, avertissements, historique);
    }

    public async Task<(CibleModerationUtilisateur? Cible, AvertissementUtilisateur? Avertissement)> AvertirAsync(
        int utilisateurId,
        int adminId,
        string message,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        var cible = await FindCibleAsync(utilisateurId, cancellationToken);
        if (cible is null || cible.EstAdministrateur)
            return (cible, null);

        var entity = new AvertissementUtilisateurEntity
        {
            UtilisateurId = utilisateurId,
            AdminId = adminId,
            Message = message,
            DateEnvoiUtc = nowUtc.UtcDateTime,
        };
        _db.AvertissementsUtilisateurs.Add(entity);
        await MarquerSignalementsTraitesAsync(utilisateurId, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return (cible, new AvertissementUtilisateur(entity.Id, entity.Message, ToUtcOffset(entity.DateEnvoiUtc)));
    }

    public async Task<(ResultatSuspensionUtilisateur Resultat, CibleModerationUtilisateur? Cible, SuspensionActive? Suspension)> SuspendreAsync(
        int utilisateurId,
        int adminId,
        TypeSuspension type,
        string motif,
        DateTimeOffset nowUtc,
        DateTimeOffset? dateFinUtc,
        CancellationToken cancellationToken = default)
    {
        await using var tx = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        var cible = await FindCibleAsync(utilisateurId, cancellationToken);
        if (cible is null) return (ResultatSuspensionUtilisateur.UtilisateurIntrouvable, null, null);
        if (cible.EstAdministrateur) return (ResultatSuspensionUtilisateur.AdministrateurInterdit, cible, null);

        DateTime now = nowUtc.UtcDateTime;
        var existante = await _db.SuspensionsUtilisateurs
            .Where(s => s.UtilisateurId == utilisateurId && s.DateLeveeUtc == null && (s.DateFinUtc == null || s.DateFinUtc > now))
            .OrderByDescending(s => s.DateDebutUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (existante is not null)
            return (ResultatSuspensionUtilisateur.DejaSuspendu, cible, ToSuspensionActive(existante));

        var entity = new SuspensionUtilisateurEntity
        {
            UtilisateurId = utilisateurId,
            AdminId = adminId,
            Type = type == TypeSuspension.Definitive
                ? ReglesModerationAdmin.TypeSuspensionDefinitive
                : ReglesModerationAdmin.TypeSuspensionTemporaire,
            Motif = motif,
            DateDebutUtc = now,
            DateFinUtc = dateFinUtc?.UtcDateTime,
        };
        _db.SuspensionsUtilisateurs.Add(entity);
        await MarquerSignalementsTraitesAsync(utilisateurId, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (tx is not null) await tx.CommitAsync(cancellationToken);

        return (ResultatSuspensionUtilisateur.Suspendu, cible, ToSuspensionActive(entity));
    }

    public async Task<(ResultatReactivationUtilisateur Resultat, CibleModerationUtilisateur? Cible)> ReactiverAsync(
        int utilisateurId,
        int adminId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        await using var tx = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        var cible = await FindCibleAsync(utilisateurId, cancellationToken);
        if (cible is null) return (ResultatReactivationUtilisateur.UtilisateurIntrouvable, null);

        DateTime now = nowUtc.UtcDateTime;
        var actives = await _db.SuspensionsUtilisateurs
            .Where(s => s.UtilisateurId == utilisateurId && s.DateLeveeUtc == null && (s.DateFinUtc == null || s.DateFinUtc > now))
            .ToListAsync(cancellationToken);

        if (actives.Count == 0)
            return (ResultatReactivationUtilisateur.NonSuspendu, cible);

        foreach (var s in actives)
        {
            s.DateLeveeUtc = now;
            s.AdminLeveeId = adminId;
        }

        await _db.SaveChangesAsync(cancellationToken);
        if (tx is not null) await tx.CommitAsync(cancellationToken);
        return (ResultatReactivationUtilisateur.Reactive, cible);
    }

    private IQueryable<LigneUtilisateurAdmin> ConstruireProjectionListe(DateTime now)
    {
        var admins = ComptesAvecRole(RoleNames.Administrateur);
        var notaires = ComptesAvecRole(RoleNames.Notaire);
        var gestionnaires = ComptesAvecRole(RoleNames.AgentGestionnaire);
        var agents = ComptesAvecRole(RoleNames.AgentImmobilier);
        var proprietaires = ComptesAvecRole(RoleNames.ProprietaireParticulier);

        return _db.Utilisateurs.AsNoTracking().Select(u => new LigneUtilisateurAdmin
        {
            Id = u.Id,
            Prenom = u.Prenom,
            Nom = u.Nom,
            Email = u.IdentityUser.Email ?? string.Empty,
            EstAdmin = admins.Contains(u.IdentityUserId),
            EstNotaire = notaires.Contains(u.IdentityUserId),
            EstAgent = gestionnaires.Contains(u.IdentityUserId) || agents.Contains(u.IdentityUserId),
            EstProprietaireRole = proprietaires.Contains(u.IdentityUserId),
            ACreeAnnonces = u.AnnoncesGerees.Any(),
            EstVerifie = _db.Notaries.Any(n => n.UserId == u.Id && n.IsVerified) || u.AgenceId != null,
            DateInscription = u.DateInscription,
            SuspensionActiveType = _db.SuspensionsUtilisateurs
                .Where(s => s.UtilisateurId == u.Id && s.DateLeveeUtc == null && (s.DateFinUtc == null || s.DateFinUtc > now))
                .OrderByDescending(s => s.DateDebutUtc)
                .Select(s => s.Type)
                .FirstOrDefault(),
            DateFinSuspension = _db.SuspensionsUtilisateurs
                .Where(s => s.UtilisateurId == u.Id && s.DateLeveeUtc == null && (s.DateFinUtc == null || s.DateFinUtc > now))
                .OrderByDescending(s => s.DateDebutUtc)
                .Select(s => s.DateFinUtc)
                .FirstOrDefault(),
            NbSignalementsEnAttente = _db.SignalementsUtilisateurs
                .Count(s => s.UtilisateurSignaleId == u.Id && s.Statut == ReglesModerationAdmin.StatutSignalementEnAttente),
            NbSignalementsTotal = _db.SignalementsUtilisateurs.Count(s => s.UtilisateurSignaleId == u.Id),
        });
    }

    private static async Task<CompteursUtilisateursAdmin> CalculerCompteursAsync(
        IQueryable<LigneUtilisateurAdmin> query,
        CancellationToken ct)
    {
        int total = await query.CountAsync(ct);
        int suspendus = await query.CountAsync(l => l.SuspensionActiveType != null, ct);
        int signales = await query.CountAsync(l => l.NbSignalementsEnAttente > 0, ct);
        return new CompteursUtilisateursAdmin(total, total - suspendus, suspendus, signales);
    }

    private async Task<CibleModerationUtilisateur?> FindCibleAsync(int utilisateurId, CancellationToken ct)
    {
        var admins = ComptesAvecRole(RoleNames.Administrateur);
        return await _db.Utilisateurs.AsNoTracking()
            .Where(u => u.Id == utilisateurId)
            .Select(u => new CibleModerationUtilisateur(
                u.Id, u.Prenom, u.Nom, u.IdentityUser.Email ?? string.Empty, admins.Contains(u.IdentityUserId)))
            .FirstOrDefaultAsync(ct);
    }

    private async Task MarquerSignalementsTraitesAsync(int utilisateurId, CancellationToken ct)
    {
        var enAttente = await _db.SignalementsUtilisateurs
            .Where(s => s.UtilisateurSignaleId == utilisateurId && s.Statut == ReglesModerationAdmin.StatutSignalementEnAttente)
            .ToListAsync(ct);
        foreach (var s in enAttente) s.Statut = ReglesModerationAdmin.StatutSignalementTraite;
    }

    private IQueryable<string> ComptesAvecRole(string role) =>
        _db.UserRoles.Where(ur => _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)).Select(ur => ur.UserId);

    private Task<List<string>> RolesDuCompteAsync(string identityUserId, CancellationToken ct) =>
        (from ur in _db.UserRoles
         join r in _db.Roles on ur.RoleId equals r.Id
         where ur.UserId == identityUserId && r.Name != null
         select r.Name!).ToListAsync(ct);
}
