using System.Linq.Expressions;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Mappers;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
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
        return await ReadNotariesAsync(EligibleNotaries(), cancellationToken);
    }

    public async Task<IReadOnlyList<Notary>> SearchNotariesAsync(string? name, string? city,
        string? province, CancellationToken cancellationToken = default)
    {
        var query = EligibleNotaries();

        // Chaque mot du nom doit correspondre : le nom et le prénom peuvent être saisis dans les deux ordres.
        foreach (var term in RechercheTexte.Normaliser(name)
                     .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            query = query.Where(ContainsText(n => n.User.Prenom + " " + n.User.Nom, term));
        }

        var cityTerm = RechercheTexte.Normaliser(city);
        if (cityTerm.Length > 0)
            query = query.Where(ContainsText(n => n.City, cityTerm));

        var provinceTerm = RechercheTexte.Normaliser(province);
        if (provinceTerm.Length > 0)
            query = query.Where(ContainsText(n => n.Province.Libelle, provinceTerm));

        return await ReadNotariesAsync(query, cancellationToken);
    }

    private IQueryable<NotaryEntity> EligibleNotaries()
    {
        return _context.Notaries
            .AsNoTracking()
            .Where(n => n.IsVerified
                && !string.IsNullOrWhiteSpace(n.User.IdentityUser.Email)
                && _context.UserRoles.Any(ur => ur.UserId == n.User.IdentityUserId
                    && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.Notaire)));
    }

    private static Expression<Func<NotaryEntity, bool>> ContainsText(
        Expression<Func<NotaryEntity, string?>> field, string term)
    {
        return Expression.Lambda<Func<NotaryEntity, bool>>(
            RechercheTexte.Contient(field.Body, term), field.Parameters);
    }

    private static async Task<IReadOnlyList<Notary>> ReadNotariesAsync(
        IQueryable<NotaryEntity> query, CancellationToken cancellationToken)
    {
        var notaries = await query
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
