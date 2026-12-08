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

    public async Task<IReadOnlyList<Notary>> GetAllNotariesAsync()
    {
        return await ReadNotariesAsync(EligibleNotaries(_context));
    }

    public async Task<Notary?> GetNotaryByIdAsync(string id)
    {
        // Les avis reçus sont déjà liés à l'utilisateur évalué dans le modèle existant.
        var notaries = await ReadNotariesAsync(EligibleNotaries(_context)
            .Where(n => n.User.IdentityUserId == id)
            .Include(n => n.User)
                .ThenInclude(u => u.AvisRecus.Where(a => a.NbEtoiles >= 1 && a.NbEtoiles <= 5))
                .ThenInclude(a => a.Auteur)
            .AsSplitQuery());

        return notaries.SingleOrDefault();
    }

    public async Task<IReadOnlyList<Notary>> SearchNotariesAsync(string? name, string? city,
        string? province)
    {
        var query = EligibleNotaries(_context);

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
            query = query.Where(ContainsText(n => n.Province == null ? null : n.Province.Libelle, provinceTerm));

        return await ReadNotariesAsync(query);
    }

    internal static IQueryable<NotaryEntity> EligibleNotaries(ApplicationDbContext context)
    {
        return context.Notaries
            .AsNoTracking()
            .Where(n => n.IsVerified && n.ProvinceId != null
                && !string.IsNullOrWhiteSpace(n.User.IdentityUser.Email)
                && context.UserRoles.Any(ur => ur.UserId == n.User.IdentityUserId
                    && context.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.Notaire)));
    }

    private static Expression<Func<NotaryEntity, bool>> ContainsText(
        Expression<Func<NotaryEntity, string?>> field, string term)
    {
        return Expression.Lambda<Func<NotaryEntity, bool>>(
            RechercheTexte.Contient(field.Body, term), field.Parameters);
    }

    private static async Task<IReadOnlyList<Notary>> ReadNotariesAsync(
        IQueryable<NotaryEntity> query)
    {
        var notaries = await query
            .Include(n => n.User).ThenInclude(u => u.IdentityUser)
            .Include(n => n.Province)
            .Include(n => n.Languages)
            .OrderBy(n => n.User.Nom)
            .ThenBy(n => n.User.Prenom)
            .ThenBy(n => n.UserId)
            .ToListAsync();

        return notaries.Select(NotaryMapper.ToDomain).ToList();
    }
}
