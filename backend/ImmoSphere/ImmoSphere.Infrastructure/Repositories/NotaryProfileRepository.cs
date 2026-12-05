using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public class NotaryProfileRepository : INotaryProfileRepository
{
    private readonly ApplicationDbContext _context;

    public NotaryProfileRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    private IQueryable<UtilisateurEntity> NotaryUsers() => _context.Utilisateurs.Where(u =>
        _context.UserRoles.Any(ur => ur.UserId == u.IdentityUserId &&
            _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.Notaire)));

    private async Task<UtilisateurEntity> GetUserAsync(string userId) =>
        await NotaryUsers().AsNoTracking().Include(u => u.IdentityUser)
            .SingleOrDefaultAsync(u => u.IdentityUserId == userId)
            ?? throw new UnauthorizedAccessException();

    private IQueryable<NotaryEntity> Profiles() => _context.Notaries.Include(n => n.Languages);

    private static NotaryProfileState ToState(NotaryEntity n) => new(
        new NotaryProfile(n.ProvinceId ?? 0, n.Street ?? "", n.Number ?? "", n.Box,
            n.PostalCode ?? "", n.City ?? "", n.Description, n.Languages.Select(l => l.Code.ToLowerInvariant()).Distinct().Order().ToArray()),
        n.IsVerified, n.VerificationRequestId);

    public async Task<NotaryProfileState?> GetAsync(string userId)
    {
        var user = await GetUserAsync(userId);
        var n = await Profiles().AsNoTracking().SingleOrDefaultAsync(n => n.UserId == user.Id);
        return n == null ? null : ToState(n);
    }

    public async Task<IReadOnlyList<NotaryProvince>> GetProvincesAsync() =>
        await _context.Provinces.AsNoTracking().OrderBy(p => p.Libelle)
            .Select(p => new NotaryProvince(p.Id, p.Libelle)).ToListAsync();

    public async Task<NotaryProfileState> SaveAsync(string userId, NotaryProfile profile)
    {
        var user = await GetUserAsync(userId);
        var id = user.Id;
        if (!await _context.Provinces.AnyAsync(p => p.Id == profile.ProvinceId))
            throw new ArgumentException("Province inconnue.");

        var n = await Profiles().SingleOrDefaultAsync(n => n.UserId == id);
        if (n == null)
        {
            n = new NotaryEntity { UserId = id };
            _context.Notaries.Add(n);
        }
        // Une modification d'adresse annule une demande en cours, pas le statut acquis.
        if (n.ProvinceId != profile.ProvinceId || n.Street != profile.Street ||
            n.Number != profile.Number || n.Box != profile.Box ||
            n.PostalCode != profile.PostalCode || n.City != profile.City)
        {
            n.VerificationRequestId = null;
        }
        n.ProvinceId = profile.ProvinceId;
        n.Street = profile.Street;
        n.Number = profile.Number;
        n.Box = profile.Box;
        n.PostalCode = profile.PostalCode;
        n.City = profile.City;
        n.Description = profile.Description;
        foreach (var language in n.Languages.Where(l => !profile.Languages.Contains(l.Code)).ToList())
        {
            _context.NotaryLanguages.Remove(language);
            n.Languages.Remove(language);
        }
        foreach (var code in profile.Languages.Where(c => n.Languages.All(l => l.Code != c)))
            n.Languages.Add(new NotaryLanguageEntity { NotaryId = id, Code = code });

        await _context.SaveChangesAsync();
        return ToState(n);
    }

    public async Task RequestVerificationAsync(string userId)
    {
        var user = await GetUserAsync(userId);
        var n = await Profiles().Include(n => n.User).ThenInclude(u => u.IdentityUser)
            .SingleOrDefaultAsync(n => n.UserId == user.Id);
        if (n?.IsVerified == true)
            return;
        if (n == null || n.ProvinceId == null || string.IsNullOrWhiteSpace(n.Street) || string.IsNullOrWhiteSpace(n.Number) ||
            string.IsNullOrWhiteSpace(n.City) || string.IsNullOrWhiteSpace(n.PostalCode) || n.Languages.Count == 0 ||
            !n.User.IdentityUser.EmailConfirmed)
            throw new ArgumentException("Complétez le profil et confirmez votre e-mail.");
        if (n.IsVerified || n.VerificationRequestId != null)
            return;
        n.VerificationRequestId = Guid.NewGuid();
        await _context.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<NotaryVerificationRequest>> GetRequestsAsync()
    {
        var rows = await Profiles().AsNoTracking().Include(n => n.Province)
            .Include(n => n.User).ThenInclude(u => u.IdentityUser)
            .Where(n => n.VerificationRequestId != null && !n.IsVerified &&
                NotaryUsers().Any(u => u.Id == n.UserId))
            .OrderBy(n => n.UserId).ToListAsync();
        return rows.Select(n => new NotaryVerificationRequest(n.VerificationRequestId!.Value, n.UserId,
            n.User.Prenom + " " + n.User.Nom, n.User.IdentityUser.Email ?? "", n.User.Telephone ?? n.User.IdentityUser.PhoneNumber,
            n.Province?.Libelle ?? "", ToState(n).Profile)).ToList();
    }

    public async Task DecideAsync(int notaryId, Guid requestId, bool approved)
    {
        var n = await _context.Notaries.SingleOrDefaultAsync(n => n.UserId == notaryId &&
            NotaryUsers().Any(u => u.Id == n.UserId));
        if (n == null || n.VerificationRequestId == null || n.VerificationRequestId != requestId)
            throw new KeyNotFoundException("Demande inexistante ou modifiée.");
        n.IsVerified = approved;
        n.VerificationRequestId = null;
        await _context.SaveChangesAsync();
    }
}
