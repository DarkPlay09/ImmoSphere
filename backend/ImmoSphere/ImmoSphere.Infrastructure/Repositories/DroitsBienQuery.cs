using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Règle commune de droits d'écriture sur les annonces : l'annonceur lui-même, un agent gestionnaire
/// de l'agence à laquelle appartient l'annonceur, ou un administrateur de la plateforme.
/// </summary>
internal static class DroitsBienQuery
{
    internal static IQueryable<BienEntity> BiensGerables(ApplicationDbContext db, string identityUserId)
    {
        var agencesGerees = AgencesDuGestionnaire(db, identityUserId);
        var estAdmin = UtilisateursAdministrateurs(db, identityUserId);
        return db.Biens.Where(b =>
            estAdmin.Any()
            || b.Annonceur.IdentityUserId == identityUserId
            || (b.Annonceur.AgenceId != null && agencesGerees.Contains(b.Annonceur.AgenceId.Value)));
    }

    /// <summary>Annonces gérables par l'utilisateur qui ne sont pas vendues (un bien vendu n'est pas modifiable).</summary>
    internal static IQueryable<BienEntity> BiensModifiables(ApplicationDbContext db, string identityUserId) =>
        BiensGerables(db, identityUserId)
            .Where(b => b.EtatVente == null || b.EtatVente.Libelle != EtatsCommerciauxBien.Vendu);

    internal static Task<bool> EstAdministrateurAsync(
        ApplicationDbContext db,
        string identityUserId,
        CancellationToken cancellationToken) =>
        UtilisateursAdministrateurs(db, identityUserId).AnyAsync(cancellationToken);

    internal static async Task<bool> PeutGererBienAsync(
        ApplicationDbContext db,
        string identityUserId,
        int annonceurId,
        CancellationToken cancellationToken)
    {
        if (await EstAdministrateurAsync(db, identityUserId, cancellationToken))
        {
            return true;
        }

        var annonceur = await db.Utilisateurs
            .AsNoTracking()
            .Where(u => u.Id == annonceurId)
            .Select(u => new { u.IdentityUserId, u.AgenceId })
            .SingleOrDefaultAsync(cancellationToken);

        if (annonceur is null)
        {
            return false;
        }

        if (annonceur.IdentityUserId == identityUserId)
        {
            return true;
        }

        if (annonceur.AgenceId is not int agenceId)
        {
            return false;
        }

        return await AgencesDuGestionnaire(db, identityUserId)
            .AnyAsync(id => id == agenceId, cancellationToken);
    }

    /// <summary>
    /// Vrai si le bien appartient à une agence et que l'utilisateur n'est pas gestionnaire de cette agence
    /// ni administrateur. Empêche un agent simple d'annuler une vente en contournant l'endpoint gestionnaire.
    /// </summary>
    internal static async Task<bool> EstBienAgenceHorsGestionnaireAsync(
        ApplicationDbContext db,
        string identityUserId,
        int annonceurId,
        CancellationToken cancellationToken)
    {
        if (await EstAdministrateurAsync(db, identityUserId, cancellationToken))
        {
            return false;
        }

        int? agenceId = await db.Utilisateurs
            .AsNoTracking()
            .Where(u => u.Id == annonceurId)
            .Select(u => u.AgenceId)
            .SingleOrDefaultAsync(cancellationToken);

        if (agenceId is not int idAgence)
        {
            return false;
        }

        return !await AgencesDuGestionnaire(db, identityUserId)
            .AnyAsync(id => id == idAgence, cancellationToken);
    }

    private static IQueryable<string> UtilisateursAdministrateurs(ApplicationDbContext db, string identityUserId) =>
        db.UserRoles
            .Where(ur => ur.UserId == identityUserId
                && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.Administrateur))
            .Select(ur => ur.UserId);

    private static IQueryable<int> AgencesDuGestionnaire(ApplicationDbContext db, string identityUserId) =>
        db.Utilisateurs
            .Where(u => u.IdentityUserId == identityUserId
                && u.AgenceId != null
                && db.UserRoles.Any(ur => ur.UserId == identityUserId
                    && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.AgentGestionnaire)))
            .Select(u => u.AgenceId!.Value);
}
