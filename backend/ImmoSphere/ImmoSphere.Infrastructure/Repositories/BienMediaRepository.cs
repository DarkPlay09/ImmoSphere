using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public sealed class BienMediaRepository : IBienMediaRepository
{
    private readonly ApplicationDbContext _context;
    public BienMediaRepository(ApplicationDbContext context) => _context = context;

    public async Task<IReadOnlyList<Vue360Brouillon>?> GetVues360Async(string identityUserId, int bienId, CancellationToken cancellationToken)
    {
        if (!await OwnedEditableListings(identityUserId).AnyAsync(b => b.Id == bienId, cancellationToken)) return null;
        return await _context.Vues360.AsNoTracking().Where(v => v.BienId == bienId).OrderBy(v => v.Ordre)
            .Select(v => new Vue360Brouillon(v.Id, v.Libelle, v.Chemin, v.Ordre, v.TexteAlternatif)).ToListAsync(cancellationToken);
    }

    public async Task<Vue360Brouillon> AddVue360Async(string identityUserId, int bienId, string path, string label, string alternativeText, CancellationToken cancellationToken)
    {
        if (!await OwnedEditableListings(identityUserId).AnyAsync(b => b.Id == bienId, cancellationToken)) throw new InvalidOperationException("L’annonce est introuvable.");
        int nextOrder = (await _context.Vues360.Where(v => v.BienId == bienId).Select(v => (int?)v.Ordre).MaxAsync(cancellationToken) ?? -1) + 1;
        var entity = new Vue360Entity { BienId = bienId, Chemin = path, Libelle = label, TexteAlternatif = alternativeText, Ordre = nextOrder };
        _context.Vues360.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return new(entity.Id, entity.Libelle, entity.Chemin, entity.Ordre, entity.TexteAlternatif);
    }

    public async Task<string?> DeleteVue360Async(string identityUserId, int bienId, int vueId, CancellationToken cancellationToken)
    {
        Vue360Entity? entity = await OwnedVues(identityUserId, bienId).SingleOrDefaultAsync(v => v.Id == vueId, cancellationToken);
        if (entity is null) return null;
        string path = entity.Chemin;
        _context.Vues360.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        await NormalizeOrderAsync(bienId, cancellationToken);
        return path;
    }

    public async Task<bool> ReorderVues360Async(string identityUserId, int bienId, IReadOnlyList<int> vueIds, CancellationToken cancellationToken)
    {
        List<Vue360Entity> vues = await OwnedVues(identityUserId, bienId).ToListAsync(cancellationToken);
        if (vues.Count != vueIds.Count || !vues.Select(v => v.Id).ToHashSet().SetEquals(vueIds)) return false;
        var order = vueIds.Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);
        foreach (Vue360Entity vue in vues) vue.Ordre = order[vue.Id];
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<FichierPebBrouillon?> GetPebAsync(string identityUserId, int bienId, CancellationToken cancellationToken) =>
        OwnedEditableListings(identityUserId).AsNoTracking().Where(b => b.Id == bienId).Select(b => new FichierPebBrouillon(b.CheminPeb)).SingleOrDefaultAsync(cancellationToken);

    public async Task<(bool Found, string? PreviousPath)> ReplacePebAsync(string identityUserId, int bienId, string path, CancellationToken cancellationToken)
    {
        BienEntity? bien = await OwnedEditableListings(identityUserId).SingleOrDefaultAsync(b => b.Id == bienId, cancellationToken);
        if (bien is null) return (false, null);
        string? previous = bien.CheminPeb;
        bien.CheminPeb = path;
        await _context.SaveChangesAsync(cancellationToken);
        return (true, previous);
    }

    public async Task<(bool Found, string? PreviousPath)> DeletePebAsync(string identityUserId, int bienId, CancellationToken cancellationToken)
    {
        BienEntity? bien = await OwnedEditableListings(identityUserId).SingleOrDefaultAsync(b => b.Id == bienId, cancellationToken);
        if (bien is null) return (false, null);
        string? previous = bien.CheminPeb;
        bien.CheminPeb = null;
        await _context.SaveChangesAsync(cancellationToken);
        return (true, previous);
    }

    private IQueryable<BienEntity> OwnedEditableListings(string identityUserId) =>
        DroitsBienQuery.BiensGerables(_context, identityUserId);

    private IQueryable<Vue360Entity> OwnedVues(string identityUserId, int bienId)
    {
        var biensGerables = DroitsBienQuery.BiensGerables(_context, identityUserId).Select(b => b.Id);
        return _context.Vues360.Where(v => v.BienId == bienId && biensGerables.Contains(bienId));
    }
    private async Task NormalizeOrderAsync(int bienId, CancellationToken cancellationToken)
    {
        List<Vue360Entity> vues = await _context.Vues360.Where(v => v.BienId == bienId).OrderBy(v => v.Ordre).ToListAsync(cancellationToken);
        for (int i = 0; i < vues.Count; i++) vues[i].Ordre = i;
        await _context.SaveChangesAsync(cancellationToken);
    }
}
