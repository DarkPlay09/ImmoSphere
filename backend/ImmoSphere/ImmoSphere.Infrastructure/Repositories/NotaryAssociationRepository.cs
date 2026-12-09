using System.Globalization;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Exceptions.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Configurations;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ImmoSphere.Infrastructure.Repositories;

public class NotaryAssociationRepository : INotaryAssociationRepository
{
    private readonly ApplicationDbContext _context;

    public NotaryAssociationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<NotaryAssociationReceipt> CreateAsync(string identityUserId, string notaryId,
        int bienId, string? message)
    {
        var user = await _context.Utilisateurs.AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => new { u.Id, u.IdentityUser.Email })
            .SingleOrDefaultAsync();
        if (user is null || string.IsNullOrWhiteSpace(user.Email))
            throw new UnauthorizedAccessException("Aucun profil utilisateur avec une adresse e-mail valide.");

        var notary = await NotariesRepository.EligibleNotaries(_context)
            .Include(n => n.User)
            .SingleOrDefaultAsync(n => n.User.IdentityUserId == notaryId);
        if (notary is null)
            throw new KeyNotFoundException("Notaire vérifié introuvable.");

        var bien = await _context.Biens.AsNoTracking()
            .SingleOrDefaultAsync(b => b.Id == bienId && b.StatutPublication == StatutAnnonce.Publiee);
        if (bien is null)
            throw new KeyNotFoundException("Bien publié introuvable.");

        if (!await _context.Favoris.AnyAsync(f => f.UtilisateurId == user.Id && f.BienId == bienId))
            throw new UnauthorizedAccessException("Ce bien ne figure pas dans vos favoris.");

        var active = await FindActiveAsync(user.Id, bienId);
        if (active is not null)
            return ExistingReceipt(active, notary, bien, message);

        var request = new NotaryAssociationEntity
        {
            Id = Guid.NewGuid(),
            UtilisateurId = user.Id,
            NotaryId = notary.UserId,
            BienId = bienId,
            Message = message,
            StatusId = NotaryAssociationStatuses.Pending,
            SubmittedAtUtc = DateTime.UtcNow
        };
        _context.NotaryAssociations.Add(request);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: NotaryAssociationConfiguration.ActiveIndex
            })
        {
            // Deux envois simultanés : l'index protège la base contre les doublons.
            _context.Entry(request).State = EntityState.Detached;
            active = await FindActiveAsync(user.Id, bienId);
            if (active is null)
                throw new NotaryAssociationConflictException();
            return ExistingReceipt(active, notary, bien, message);
        }

        return ToReceipt(request, notary, bien);
    }

    private Task<NotaryAssociationEntity?> FindActiveAsync(int userId, int bienId)
    {
        return _context.NotaryAssociations.AsNoTracking().SingleOrDefaultAsync(r =>
            r.UtilisateurId == userId && r.BienId == bienId && (r.StatusId == NotaryAssociationStatuses.Pending ||
                r.StatusId == NotaryAssociationStatuses.Accepted));
    }

    private static NotaryAssociationReceipt ExistingReceipt(NotaryAssociationEntity request,
        NotaryEntity notary, BienEntity bien, string? message)
    {
        // Une nouvelle tentative identique retourne le reçu initial sans créer de doublon.
        if (request.StatusId != NotaryAssociationStatuses.Pending ||
            request.NotaryId != notary.UserId || request.Message != message)
            throw new NotaryAssociationConflictException();
        return ToReceipt(request, notary, bien);
    }

    private static NotaryAssociationReceipt ToReceipt(NotaryAssociationEntity request,
        NotaryEntity notary, BienEntity bien)
    {
        var location = $"{bien.CodePostal} {bien.Localite}".Trim();
        return new NotaryAssociationReceipt(request.Id, notary.User.IdentityUserId,
            bien.Id.ToString(CultureInfo.InvariantCulture),
            $"{notary.User.Prenom} {notary.User.Nom}".Trim(), null,
            string.IsNullOrWhiteSpace(bien.Titre) ? $"Bien #{bien.Id}" : bien.Titre,
            string.IsNullOrWhiteSpace(location) ? null : location,
            request.SubmittedAtUtc, "pending");
    }
}
