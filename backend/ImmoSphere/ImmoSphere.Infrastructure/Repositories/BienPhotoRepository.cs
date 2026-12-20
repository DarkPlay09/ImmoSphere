using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public sealed class BienPhotoRepository : IBienPhotoRepository
{
    private readonly ApplicationDbContext _context;

    public BienPhotoRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<string?> GetDraftPhotoPathAsync(
        string identityUserId,
        int bienId,
        int photoId,
        CancellationToken cancellationToken)
    {
        return OwnedImages(identityUserId, bienId)
            .Where(i => i.Id == photoId && (i.Bien!.StatutPublication == StatutAnnonce.Brouillon
                || i.Bien.StatutPublication == StatutAnnonce.Publiee))
            .Select(i => i.Chemin)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PhotoBrouillon>?> GetAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken)
    {
        bool exists = await OwnedEditableListings(identityUserId)
            .AnyAsync(b => b.Id == bienId, cancellationToken);
        if (!exists)
        {
            return null;
        }

        return await _context.Images
            .AsNoTracking()
            .Where(i => i.BienId == bienId)
            .OrderBy(i => i.Ordre)
            .Select(i => new PhotoBrouillon(
                i.Id,
                i.Chemin,
                i.Ordre,
                i.TexteAlternatif,
                i.EstRetoucheeParIa))
            .ToListAsync(cancellationToken);
    }

    public async Task<PhotoBrouillon> AddAsync(
        string identityUserId,
        int bienId,
        string path,
        string alternativeText,
        CancellationToken cancellationToken,
        bool estRetoucheeParIa)
    {
        bool exists = await DroitsBienQuery.BiensModifiables(_context, identityUserId)
            .AnyAsync(b => b.Id == bienId, cancellationToken);
        if (!exists)
        {
            throw new InvalidOperationException("Le brouillon est introuvable.");
        }

        int nextOrder = await _context.Images
            .Where(i => i.BienId == bienId)
            .Select(i => (int?)i.Ordre)
            .MaxAsync(cancellationToken) ?? -1;

        var entity = new ImageEntity
        {
            BienId = bienId,
            Chemin = path,
            Ordre = nextOrder + 1,
            TexteAlternatif = alternativeText,
            EstRetoucheeParIa = estRetoucheeParIa
        };
        _context.Images.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return new PhotoBrouillon(
            entity.Id,
            entity.Chemin,
            entity.Ordre,
            entity.TexteAlternatif,
            entity.EstRetoucheeParIa);
    }

    public async Task<string?> DeleteAsync(
        string identityUserId,
        int bienId,
        int photoId,
        CancellationToken cancellationToken)
    {
        ImageEntity? entity = await OwnedImages(identityUserId, bienId)
            .Where(i => i.Id == photoId)
            .SingleOrDefaultAsync(cancellationToken);
        if (entity is null)
        {
            return null;
        }

        string path = entity.Chemin;
        _context.Images.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        await NormalizeOrderAsync(bienId, cancellationToken);
        return path;
    }

    public async Task<bool> ReorderAsync(
        string identityUserId,
        int bienId,
        IReadOnlyList<int> photoIds,
        CancellationToken cancellationToken)
    {
        List<ImageEntity> images = await OwnedImages(identityUserId, bienId)
            .ToListAsync(cancellationToken);
        if (images.Count != photoIds.Count
            || !images.Select(i => i.Id).ToHashSet()
                .SetEquals(photoIds))
        {
            return false;
        }

        var orderById = photoIds
            .Select((id, order) => (id, order))
            .ToDictionary(item => item.id, item => item.order);
        foreach (ImageEntity image in images)
        {
            image.Ordre = orderById[image.Id];
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RenameAsync(
        string identityUserId,
        int bienId,
        int photoId,
        string alternativeText,
        CancellationToken cancellationToken)
    {
        ImageEntity? image = await OwnedImages(identityUserId, bienId)
            .SingleOrDefaultAsync(item => item.Id == photoId, cancellationToken);
        if (image is null)
        {
            return false;
        }

        image.TexteAlternatif = alternativeText;
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SetMainAsync(
        string identityUserId,
        int bienId,
        int photoId,
        CancellationToken cancellationToken)
    {
        List<ImageEntity> images = await OwnedImages(identityUserId, bienId)
            .OrderBy(i => i.Ordre)
            .ToListAsync(cancellationToken);
        ImageEntity? selected = images.SingleOrDefault(i => i.Id == photoId);
        if (selected is null)
        {
            return false;
        }

        selected.Ordre = 0;
        int order = 1;
        foreach (ImageEntity image in images.Where(i => i.Id != photoId))
        {
            image.Ordre = order++;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    private IQueryable<BienEntity> OwnedEditableListings(string identityUserId) =>
        DroitsBienQuery.BiensGerables(_context, identityUserId);

    private IQueryable<ImageEntity> OwnedImages(
        string identityUserId,
        int bienId)
    {
        var biensModifiables = DroitsBienQuery.BiensModifiables(_context, identityUserId).Select(b => b.Id);
        return _context.Images.Where(i =>
            i.BienId == bienId
            && biensModifiables.Contains(bienId));
    }

    private async Task NormalizeOrderAsync(
        int bienId,
        CancellationToken cancellationToken)
    {
        List<ImageEntity> images = await _context.Images
            .Where(i => i.BienId == bienId)
            .OrderBy(i => i.Ordre)
            .ToListAsync(cancellationToken);
        for (int index = 0; index < images.Count; index++)
        {
            images[index].Ordre = index;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
