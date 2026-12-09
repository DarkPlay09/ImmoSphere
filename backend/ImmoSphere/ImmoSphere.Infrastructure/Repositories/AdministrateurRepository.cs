using System.Data;
using System.Globalization;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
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

    public AdministrateurRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<PageAdministrateurs> ListAsync(
        RechercheAdministrateurs recherche,
        string currentIdentityUserId,
        CancellationToken cancellationToken)
    {
        var comptesAdmin = ComptesAvecRole(RoleNames.Administrateur);

        var query = _db.Utilisateurs
            .AsNoTracking()
            .Where(u => comptesAdmin.Contains(u.IdentityUserId));

        if (!string.IsNullOrEmpty(recherche.Texte))
        {
            string motif = recherche.Texte.ToLower();
            query = query.Where(u =>
                (u.Prenom + " " + u.Nom).ToLower().Contains(motif)
                || (u.Nom + " " + u.Prenom).ToLower().Contains(motif)
                || (u.IdentityUser.Email != null && u.IdentityUser.Email.ToLower().Contains(motif)));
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
        string motif = texte.ToLower();
        var admins = ComptesAvecRole(RoleNames.Administrateur);
        var notaires = ComptesAvecRole(RoleNames.Notaire);
        var gestionnaires = ComptesAvecRole(RoleNames.AgentGestionnaire);
        var agents = ComptesAvecRole(RoleNames.AgentImmobilier);

        var lignes = await _db.Utilisateurs
            .AsNoTracking()
            .Where(u =>
                (u.Prenom + " " + u.Nom).ToLower().Contains(motif)
                || (u.Nom + " " + u.Prenom).ToLower().Contains(motif)
                || (u.IdentityUser.Email != null && u.IdentityUser.Email.ToLower().Contains(motif)))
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
                string rolePrincipal = l.EstAdmin
                    ? RoleNames.Administrateur
                    : l.EstNotaire
                        ? RoleNames.Notaire
                        : l.EstGestionnaire
                            ? RoleNames.AgentGestionnaire
                            : l.EstAgent
                                ? RoleNames.AgentImmobilier
                                : RoleNames.Client;

                RaisonIneligibiliteAdmin? raison = l.EstAdmin
                    ? RaisonIneligibiliteAdmin.DejaAdministrateur
                    : aRolePro
                        ? RaisonIneligibiliteAdmin.RoleProfessionnelExistant
                        : null;

                return new CandidatAdministrateur(
                    l.Id,
                    l.Prenom,
                    l.Nom,
                    l.Email,
                    rolePrincipal,
                    l.EstAdmin,
                    raison is null,
                    raison);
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

        var utilisateur = await _db.Utilisateurs
            .Include(u => u.IdentityUser)
            .FirstOrDefaultAsync(u => u.Id == utilisateurId, cancellationToken);

        if (utilisateur is null)
        {
            return (ResultatAttributionAdmin.UtilisateurIntrouvable, null);
        }

        var rolesUtilisateur = await RolesDuCompteAsync(utilisateur.IdentityUserId, cancellationToken);
        if (rolesUtilisateur.Contains(RoleNames.Administrateur))
        {
            return (ResultatAttributionAdmin.DejaAdministrateur, null);
        }

        if (rolesUtilisateur.Any(r => RolesProfessionnels.Contains(r)))
        {
            return (ResultatAttributionAdmin.RoleProfessionnelExistant, null);
        }

        string adminRoleId = await _db.Roles
            .Where(r => r.Name == RoleNames.Administrateur)
            .Select(r => r.Id)
            .SingleAsync(cancellationToken);

        _db.UserRoles.Add(new IdentityUserRole<string>
        {
            UserId = utilisateur.IdentityUserId,
            RoleId = adminRoleId,
        });

        await RemplacerDateAttributionClaimAsync(utilisateur.IdentityUserId, dateAttribution, cancellationToken);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException ex) when (EstConflitConcurrencePostgres(ex))
        {
            return (ResultatAttributionAdmin.DejaAdministrateur, null);
        }

        var compte = new AdministrateurCompte(
            utilisateur.Id,
            utilisateur.IdentityUserId,
            utilisateur.Prenom,
            utilisateur.Nom,
            utilisateur.IdentityUser.Email ?? string.Empty,
            dateAttribution,
            utilisateur.IdentityUser.EmailConfirmed ? StatutAdministrateur.Actif : StatutAdministrateur.EnAttente);

        return (ResultatAttributionAdmin.Attribue, compte);
    }

    public async Task<(ResultatRetraitAdmin Resultat, AdministrateurCompte? Compte)> RetirerDroitsAsync(
        int utilisateurId,
        CancellationToken cancellationToken)
    {
        await using var transaction = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        var utilisateur = await _db.Utilisateurs
            .Include(u => u.IdentityUser)
            .FirstOrDefaultAsync(u => u.Id == utilisateurId, cancellationToken);

        if (utilisateur is null)
        {
            return (ResultatRetraitAdmin.UtilisateurIntrouvable, null);
        }

        string? adminRoleId = await _db.Roles
            .Where(r => r.Name == RoleNames.Administrateur)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (adminRoleId is null)
        {
            return (ResultatRetraitAdmin.NonAdministrateur, null);
        }

        var lienAdmin = await _db.UserRoles
            .FirstOrDefaultAsync(
                ur => ur.UserId == utilisateur.IdentityUserId && ur.RoleId == adminRoleId,
                cancellationToken);

        if (lienAdmin is null)
        {
            return (ResultatRetraitAdmin.NonAdministrateur, null);
        }

        int nombreAdmins = await _db.UserRoles
            .CountAsync(ur => ur.RoleId == adminRoleId, cancellationToken);

        if (nombreAdmins <= 1)
        {
            return (ResultatRetraitAdmin.DernierAdministrateur, null);
        }

        _db.UserRoles.Remove(lienAdmin);

        var anciensClaims = await _db.UserClaims
            .Where(c => c.UserId == utilisateur.IdentityUserId && c.ClaimType == AdminClaimTypes.DateAttributionAdmin)
            .ToListAsync(cancellationToken);
        _db.UserClaims.RemoveRange(anciensClaims);

        // Conserve un rôle Client si le compte n'aurait plus aucun rôle après le retrait.
        bool aAutreRole = await _db.UserRoles
            .AnyAsync(ur => ur.UserId == utilisateur.IdentityUserId && ur.RoleId != adminRoleId, cancellationToken);

        if (!aAutreRole)
        {
            string? clientRoleId = await _db.Roles
                .Where(r => r.Name == RoleNames.Client)
                .Select(r => r.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (clientRoleId is not null)
            {
                _db.UserRoles.Add(new IdentityUserRole<string>
                {
                    UserId = utilisateur.IdentityUserId,
                    RoleId = clientRoleId,
                });
            }
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            return (ResultatRetraitAdmin.NonAdministrateur, null);
        }
        catch (DbUpdateException ex) when (EstConflitConcurrencePostgres(ex))
        {
            return (ResultatRetraitAdmin.NonAdministrateur, null);
        }

        var compte = new AdministrateurCompte(
            utilisateur.Id,
            utilisateur.IdentityUserId,
            utilisateur.Prenom,
            utilisateur.Nom,
            utilisateur.IdentityUser.Email ?? string.Empty,
            null,
            utilisateur.IdentityUser.EmailConfirmed ? StatutAdministrateur.Actif : StatutAdministrateur.EnAttente);

        return (ResultatRetraitAdmin.Retire, compte);
    }

    private IQueryable<string> ComptesAvecRole(string role) =>
        _db.UserRoles
            .Where(ur => _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role))
            .Select(ur => ur.UserId);

    private Task<List<string>> RolesDuCompteAsync(string identityUserId, CancellationToken cancellationToken) =>
        (from ur in _db.UserRoles
         join r in _db.Roles on ur.RoleId equals r.Id
         where ur.UserId == identityUserId && r.Name != null
         select r.Name!).ToListAsync(cancellationToken);

    private async Task RemplacerDateAttributionClaimAsync(
        string identityUserId,
        DateTimeOffset dateAttribution,
        CancellationToken cancellationToken)
    {
        var anciens = await _db.UserClaims
            .Where(c => c.UserId == identityUserId && c.ClaimType == AdminClaimTypes.DateAttributionAdmin)
            .ToListAsync(cancellationToken);

        if (anciens.Count > 0)
        {
            _db.UserClaims.RemoveRange(anciens);
        }

        _db.UserClaims.Add(new IdentityUserClaim<string>
        {
            UserId = identityUserId,
            ClaimType = AdminClaimTypes.DateAttributionAdmin,
            ClaimValue = dateAttribution.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
        });
    }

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
