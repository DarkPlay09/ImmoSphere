using System.Data;
using System.Globalization;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Accès aux données pour la gestion des administrateurs (UC35).
/// Lecture sans suivi (AsNoTracking), filtrage et pagination côté base ; mutations atomiques.
/// </summary>
public sealed class AdministrateurRepository : IAdministrateurRepository
{
    private static readonly string[] RolesProfessionnels =
    [
        RoleNames.AgentImmobilier,
        RoleNames.AgentGestionnaire,
        RoleNames.Notaire,
    ];

    private readonly ApplicationDbContext _db;

    public AdministrateurRepository(ApplicationDbContext db) => _db = db;

    public async Task<PageAdministrateurs> ListAsync(
        RechercheAdministrateurs recherche,
        string currentIdentityUserId,
        CancellationToken cancellationToken)
    {
        var comptesAdmin = ComptesAvecRole(RoleNames.Administrateur);
        var query = _db.Utilisateurs.AsNoTracking().Where(u => comptesAdmin.Contains(u.IdentityUserId));

        if (!string.IsNullOrEmpty(recherche.Texte))
        {
            query = FiltrerParTexte(query, recherche.Texte);
        }

        int total = await query.CountAsync(cancellationToken);
        int totalPages = total == 0 ? 1 : (int)Math.Ceiling(total / (double)recherche.TaillePage);
        int skip = (recherche.Page - 1) * recherche.TaillePage;

        var lignes = await query
            .OrderByDescending(u => u.IdentityUserId == currentIdentityUserId)
            .ThenBy(u => u.Nom)
            .ThenBy(u => u.Prenom)
            .Skip(skip)
            .Take(recherche.TaillePage)
            .Select(u => new
            {
                u.Id,
                u.IdentityUserId,
                u.Prenom,
                u.Nom,
                Email = u.IdentityUser.Email ?? string.Empty,
                u.IdentityUser.EmailConfirmed,
                DateAttributionRaw = _db.UserClaims
                    .Where(c => c.UserId == u.IdentityUserId && c.ClaimType == AdminClaimTypes.DateAttributionAdmin)
                    .Select(c => c.ClaimValue)
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        var elements = lignes
            .Select(l => new AdministrateurCompte(
                l.Id,
                l.IdentityUserId,
                l.Prenom,
                l.Nom,
                l.Email,
                ParseDateAttribution(l.DateAttributionRaw),
                l.EmailConfirmed ? StatutAdministrateur.Actif : StatutAdministrateur.EnAttente))
            .ToList();

        return new PageAdministrateurs(elements, total, recherche.Page, recherche.TaillePage, totalPages);
    }

    public async Task<IReadOnlyList<CandidatAdministrateur>> SearchCandidatsAsync(
        string texte,
        int limite,
        CancellationToken cancellationToken)
    {
        var admins = ComptesAvecRole(RoleNames.Administrateur);
        var notaires = ComptesAvecRole(RoleNames.Notaire);
        var gestionnaires = ComptesAvecRole(RoleNames.AgentGestionnaire);
        var agents = ComptesAvecRole(RoleNames.AgentImmobilier);

        var lignes = await FiltrerParTexte(_db.Utilisateurs.AsNoTracking(), texte)
            .OrderBy(u => admins.Contains(u.IdentityUserId))
            .ThenBy(u => u.Nom)
            .ThenBy(u => u.Prenom)
            .Take(limite)
            .Select(u => new
            {
                u.Id,
                u.Prenom,
                u.Nom,
                Email = u.IdentityUser.Email ?? string.Empty,
                EstAdmin = admins.Contains(u.IdentityUserId),
                EstNotaire = notaires.Contains(u.IdentityUserId),
                EstGestionnaire = gestionnaires.Contains(u.IdentityUserId),
                EstAgent = agents.Contains(u.IdentityUserId),
            })
            .ToListAsync(cancellationToken);

        return lignes
            .Select(l =>
            {
                bool aRolePro = l.EstNotaire || l.EstGestionnaire || l.EstAgent;
                string rolePrincipal = l.EstAdmin ? RoleNames.Administrateur
                    : l.EstNotaire ? RoleNames.Notaire
                    : l.EstGestionnaire ? RoleNames.AgentGestionnaire
                    : l.EstAgent ? RoleNames.AgentImmobilier
                    : RoleNames.Client;

                RaisonIneligibiliteAdmin? raison = l.EstAdmin ? RaisonIneligibiliteAdmin.DejaAdministrateur
                    : aRolePro ? RaisonIneligibiliteAdmin.RoleProfessionnelExistant
                    : null;

                return new CandidatAdministrateur(
                    l.Id, l.Prenom, l.Nom, l.Email, rolePrincipal, l.EstAdmin, raison is null, raison);
            })
            .ToList();
    }

    public async Task<(ResultatAttributionAdmin Resultat, AdministrateurCompte? Compte)> AttribuerDroitsAsync(
        int utilisateurId,
        DateTimeOffset dateAttribution,
        CancellationToken cancellationToken)
    {
        await using var transaction = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        var utilisateur = await FindUtilisateurAsync(utilisateurId, cancellationToken);
        if (utilisateur is null)
            return (ResultatAttributionAdmin.UtilisateurIntrouvable, null);

        var rolesUtilisateur = await RolesDuCompteAsync(utilisateur.IdentityUserId, cancellationToken);
        if (rolesUtilisateur.Contains(RoleNames.Administrateur))
            return (ResultatAttributionAdmin.DejaAdministrateur, null);
        if (rolesUtilisateur.Any(r => RolesProfessionnels.Contains(r)))
            return (ResultatAttributionAdmin.RoleProfessionnelExistant, null);

        string adminRoleId = await FindRoleIdAsync(RoleNames.Administrateur, cancellationToken)
            ?? throw new InvalidOperationException("Rôle Administrateur introuvable.");

        _db.UserRoles.Add(new IdentityUserRole<string> { UserId = utilisateur.IdentityUserId, RoleId = adminRoleId });
        await SupprimerDateAttributionClaimsAsync(utilisateur.IdentityUserId, cancellationToken);
        _db.UserClaims.Add(new IdentityUserClaim<string>
        {
            UserId = utilisateur.IdentityUserId,
            ClaimType = AdminClaimTypes.DateAttributionAdmin,
            ClaimValue = dateAttribution.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (EstConflitConcurrencePostgres(ex))
        {
            return (ResultatAttributionAdmin.DejaAdministrateur, null);
        }

        return (ResultatAttributionAdmin.Attribue, ToCompte(utilisateur, dateAttribution));
    }

    public async Task<(ResultatRetraitAdmin Resultat, AdministrateurCompte? Compte)> RetirerDroitsAsync(
        int utilisateurId,
        CancellationToken cancellationToken)
    {
        await using var transaction = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        var utilisateur = await FindUtilisateurAsync(utilisateurId, cancellationToken);
        if (utilisateur is null)
            return (ResultatRetraitAdmin.UtilisateurIntrouvable, null);

        string? adminRoleId = await FindRoleIdAsync(RoleNames.Administrateur, cancellationToken);
        if (adminRoleId is null)
            return (ResultatRetraitAdmin.NonAdministrateur, null);

        var lienAdmin = await _db.UserRoles.FirstOrDefaultAsync(
            ur => ur.UserId == utilisateur.IdentityUserId && ur.RoleId == adminRoleId,
            cancellationToken);
        if (lienAdmin is null)
            return (ResultatRetraitAdmin.NonAdministrateur, null);

        if (await _db.UserRoles.CountAsync(ur => ur.RoleId == adminRoleId, cancellationToken) <= 1)
            return (ResultatRetraitAdmin.DernierAdministrateur, null);

        _db.UserRoles.Remove(lienAdmin);
        await SupprimerDateAttributionClaimsAsync(utilisateur.IdentityUserId, cancellationToken);
        await AssurerRoleClientSiOrphelinAsync(utilisateur.IdentityUserId, adminRoleId, cancellationToken);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return (ResultatRetraitAdmin.NonAdministrateur, null);
        }
        catch (DbUpdateException ex) when (EstConflitConcurrencePostgres(ex))
        {
            return (ResultatRetraitAdmin.NonAdministrateur, null);
        }

        return (ResultatRetraitAdmin.Retire, ToCompte(utilisateur, null));
    }

    private static IQueryable<UtilisateurEntity> FiltrerParTexte(IQueryable<UtilisateurEntity> query, string texte)
    {
        string motif = texte.ToLower();
        return query.Where(u =>
            (u.Prenom + " " + u.Nom).ToLower().Contains(motif)
            || (u.Nom + " " + u.Prenom).ToLower().Contains(motif)
            || (u.IdentityUser.Email != null && u.IdentityUser.Email.ToLower().Contains(motif)));
    }

    private Task<UtilisateurEntity?> FindUtilisateurAsync(int utilisateurId, CancellationToken cancellationToken) =>
        _db.Utilisateurs.Include(u => u.IdentityUser).FirstOrDefaultAsync(u => u.Id == utilisateurId, cancellationToken);

    private Task<string?> FindRoleIdAsync(string roleName, CancellationToken cancellationToken) =>
        _db.Roles.Where(r => r.Name == roleName).Select(r => r.Id).FirstOrDefaultAsync(cancellationToken);

    private IQueryable<string> ComptesAvecRole(string role) =>
        _db.UserRoles.Where(ur => _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)).Select(ur => ur.UserId);

    private Task<List<string>> RolesDuCompteAsync(string identityUserId, CancellationToken cancellationToken) =>
        (from ur in _db.UserRoles
         join r in _db.Roles on ur.RoleId equals r.Id
         where ur.UserId == identityUserId && r.Name != null
         select r.Name!).ToListAsync(cancellationToken);

    private async Task SupprimerDateAttributionClaimsAsync(string identityUserId, CancellationToken cancellationToken)
    {
        var anciens = await _db.UserClaims
            .Where(c => c.UserId == identityUserId && c.ClaimType == AdminClaimTypes.DateAttributionAdmin)
            .ToListAsync(cancellationToken);
        if (anciens.Count > 0)
            _db.UserClaims.RemoveRange(anciens);
    }

    private async Task AssurerRoleClientSiOrphelinAsync(string identityUserId, string adminRoleId, CancellationToken cancellationToken)
    {
        bool aAutreRole = await _db.UserRoles.AnyAsync(
            ur => ur.UserId == identityUserId && ur.RoleId != adminRoleId,
            cancellationToken);
        if (aAutreRole)
            return;

        string? clientRoleId = await FindRoleIdAsync(RoleNames.Client, cancellationToken);
        if (clientRoleId is not null)
            _db.UserRoles.Add(new IdentityUserRole<string> { UserId = identityUserId, RoleId = clientRoleId });
    }

    private static AdministrateurCompte ToCompte(UtilisateurEntity u, DateTimeOffset? dateAttribution) =>
        new(
            u.Id,
            u.IdentityUserId,
            u.Prenom,
            u.Nom,
            u.IdentityUser.Email ?? string.Empty,
            dateAttribution,
            u.IdentityUser.EmailConfirmed ? StatutAdministrateur.Actif : StatutAdministrateur.EnAttente);

    private static DateTimeOffset? ParseDateAttribution(string? raw) =>
        !string.IsNullOrWhiteSpace(raw)
        && DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)
            ? parsed
            : null;

    private static bool EstConflitConcurrencePostgres(DbUpdateException ex) =>
        ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.SerializationFailure
        };
}
