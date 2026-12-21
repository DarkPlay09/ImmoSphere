using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Retrait du rôle ASP.NET Identity « Agent gestionnaire » en conservant « Agent immobilier »
/// et le rattachement à l'agence (N4 / D1). Les droits gestionnaire étant relus en base à chaque requête
/// via <see cref="GestionAgenceRepository"/>, la révocation prend effet immédiatement.
/// </summary>
public sealed class RetraitRoleGestionnaireRepository : IRetraitRoleGestionnaireRepository
{
    private readonly ApplicationDbContext _db;

    public RetraitRoleGestionnaireRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<CibleRetraitRoleGestionnaire?> FindCibleAsync(int agentId, CancellationToken cancellationToken)
    {
        var gestionnaires = ComptesAvecRole(RoleNames.AgentGestionnaire);

        return _db.Utilisateurs
            .AsNoTracking()
            .Where(u => u.Id == agentId)
            .Select(u => new CibleRetraitRoleGestionnaire(
                u.Id,
                u.AgenceId,
                u.IdentityUserId,
                gestionnaires.Contains(u.IdentityUserId)))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<int> CountGestionnairesAsync(int agenceId, CancellationToken cancellationToken)
    {
        var gestionnaires = ComptesAvecRole(RoleNames.AgentGestionnaire);
        return AgentsAgenceQuery.Agents(_db, agenceId)
            .CountAsync(u => gestionnaires.Contains(u.IdentityUserId), cancellationToken);
    }

    public async Task<bool> RetirerRoleGestionnaireAsync(int agentId, int agenceId, CancellationToken cancellationToken)
    {
        await using var transaction = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var utilisateur = await _db.Utilisateurs
            .FirstOrDefaultAsync(u => u.Id == agentId && u.AgenceId == agenceId, cancellationToken);
        if (utilisateur is null)
        {
            return false;
        }

        // Vérification sous transaction pour garantir qu'au moins un gestionnaire subsiste.
        if (await CountGestionnairesAsync(agenceId, cancellationToken) <= 1)
        {
            return false;
        }

        string? managerRoleId = await _db.Roles
            .Where(r => r.Name == RoleNames.AgentGestionnaire)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (managerRoleId is null)
        {
            return false;
        }

        var managerUserRole = await _db.UserRoles
            .FirstOrDefaultAsync(
                ur => ur.UserId == utilisateur.IdentityUserId && ur.RoleId == managerRoleId,
                cancellationToken);
        if (managerUserRole is null)
        {
            return false;
        }

        // Garantit que l'utilisateur conserve le rôle AgentImmobilier afin de rester dans l'équipe et garder ses annonces.
        string? agentRoleId = await _db.Roles
            .Where(r => r.Name == RoleNames.AgentImmobilier)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (agentRoleId is not null)
        {
            bool hasAgentRole = await _db.UserRoles.AnyAsync(
                ur => ur.UserId == utilisateur.IdentityUserId && ur.RoleId == agentRoleId,
                cancellationToken);
            if (!hasAgentRole)
            {
                _db.UserRoles.Add(new IdentityUserRole<string>
                {
                    UserId = utilisateur.IdentityUserId,
                    RoleId = agentRoleId,
                });
            }
        }

        _db.UserRoles.Remove(managerUserRole);

        var lienAdminAgence = await _db.AgencesAdministrateurs
            .FirstOrDefaultAsync(a => a.AgenceId == agenceId && a.UtilisateurId == agentId, cancellationToken);
        if (lienAdminAgence is not null)
        {
            _db.AgencesAdministrateurs.Remove(lienAdminAgence);
        }

        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }

    private IQueryable<string> ComptesAvecRole(string role) =>
        _db.UserRoles
            .Where(ur => _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role))
            .Select(ur => ur.UserId);
}
