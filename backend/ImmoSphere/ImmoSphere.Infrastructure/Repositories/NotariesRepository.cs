using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Mappers;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public class NotariesRepository : INotariesRepository
{
    private readonly ApplicationDbContext _context;

    public NotariesRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Notary>> GetAllNotariesAsync(CancellationToken cancellationToken = default)
    {
        var notaries = await _context.Notaries
            .AsNoTracking()
            .Where(n => n.IsVerified
                && !string.IsNullOrWhiteSpace(n.User.IdentityUser.Email)
                && _context.UserRoles.Any(ur => ur.UserId == n.User.IdentityUserId
                    && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.Notaire)))
            .Include(n => n.User).ThenInclude(u => u.IdentityUser)
            .Include(n => n.Province)
            .Include(n => n.Languages)
            .OrderBy(n => n.User.Nom)
            .ThenBy(n => n.User.Prenom)
            .ThenBy(n => n.UserId)
            .ToListAsync(cancellationToken);

        return notaries.Select(NotaryMapper.ToDomain).ToList();
    }
}
