using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>Lecture directe (AsNoTracking) de la suspension active d'un utilisateur, calculée à la volée.</summary>
public sealed class VerificationSuspensionRepository : IVerificationSuspensionRepository
{
    private readonly ApplicationDbContext _db;

    public VerificationSuspensionRepository(ApplicationDbContext db) => _db = db;

    public Task<SuspensionActive?> GetActiveByEmailAsync(
        string email,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        string normalized = email.Trim().ToUpperInvariant();
        DateTime now = nowUtc.UtcDateTime;

        return _db.SuspensionsUtilisateurs
            .AsNoTracking()
            .Where(s =>
                s.Utilisateur.IdentityUser.NormalizedEmail == normalized
                && s.DateLeveeUtc == null
                && (s.DateFinUtc == null || s.DateFinUtc > now))
            .OrderByDescending(s => s.DateDebutUtc)
            .Select(s => new SuspensionActive(
                s.Id,
                s.Type == ReglesModerationAdmin.TypeSuspensionDefinitive
                    ? TypeSuspension.Definitive
                    : TypeSuspension.Temporaire,
                s.Motif,
                new DateTimeOffset(DateTime.SpecifyKind(s.DateDebutUtc, DateTimeKind.Utc)),
                s.DateFinUtc.HasValue
                    ? new DateTimeOffset(DateTime.SpecifyKind(s.DateFinUtc.Value, DateTimeKind.Utc))
                    : null))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<SuspensionActive?> GetActiveByIdentityUserIdAsync(
        string identityUserId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        DateTime now = nowUtc.UtcDateTime;

        return _db.SuspensionsUtilisateurs
            .AsNoTracking()
            .Where(s =>
                s.Utilisateur.IdentityUserId == identityUserId
                && s.DateLeveeUtc == null
                && (s.DateFinUtc == null || s.DateFinUtc > now))
            .OrderByDescending(s => s.DateDebutUtc)
            .Select(s => new SuspensionActive(
                s.Id,
                s.Type == ReglesModerationAdmin.TypeSuspensionDefinitive
                    ? TypeSuspension.Definitive
                    : TypeSuspension.Temporaire,
                s.Motif,
                new DateTimeOffset(DateTime.SpecifyKind(s.DateDebutUtc, DateTimeKind.Utc)),
                s.DateFinUtc.HasValue
                    ? new DateTimeOffset(DateTime.SpecifyKind(s.DateFinUtc.Value, DateTimeKind.Utc))
                    : null))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
