using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Définition unique des agents d'une agence (UC26), partagée par l'équipe et l'abonnement :
/// les utilisateurs rattachés à l'agence qui ont le rôle Identity « Agent immobilier » ou « Agent gestionnaire ».
/// </summary>
internal static class AgentsAgenceQuery
{
    internal static IQueryable<UtilisateurEntity> Agents(ApplicationDbContext db, int agenceId) =>
        db.Utilisateurs.Where(u => u.AgenceId == agenceId
            && db.UserRoles.Any(ur => ur.UserId == u.IdentityUserId
                && db.Roles.Any(r => r.Id == ur.RoleId
                    && (r.Name == RoleNames.AgentGestionnaire || r.Name == RoleNames.AgentImmobilier))));
}
