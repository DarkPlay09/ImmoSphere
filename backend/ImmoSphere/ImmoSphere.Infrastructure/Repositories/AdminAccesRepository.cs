using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>Vérifie en base le rôle Administrateur actif d'un utilisateur Identity.</summary>
public sealed class AdminAccesRepository : IAdminAccesRepository
{
    private readonly ApplicationDbContext _db;

    public AdminAccesRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<AccesAdministrateur?> FindAccesAsync(string identityUserId, CancellationToken cancellationToken)
    {
        var comptesAdmin =
            from ur in _db.UserRoles
            join r in _db.Roles on ur.RoleId equals r.Id
            where r.Name == RoleNames.Administrateur
            select ur.UserId;

        return _db.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId && comptesAdmin.Contains(u.IdentityUserId))
            .Select(u => new AccesAdministrateur(
                u.Id,
                u.IdentityUserId,
                u.Prenom,
                u.Nom,
                u.IdentityUser.Email ?? string.Empty))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
