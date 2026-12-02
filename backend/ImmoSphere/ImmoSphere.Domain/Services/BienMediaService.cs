using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public sealed class BienMediaService : IBienMediaService
{
    private readonly IBienMediaRepository _repository;
    private readonly IBienAssetStorage _storage;
    private readonly ConfigurationAnnonces _configuration;

    public BienMediaService(IBienMediaRepository repository, IBienAssetStorage storage, ConfigurationAnnonces configuration)
    {
        _repository = repository;
        _storage = storage;
        _configuration = configuration;
    }

    public Task<IReadOnlyList<Vue360Brouillon>?> GetVues360Async(string identityUserId, int bienId, CancellationToken cancellationToken)
    {
        Validate(identityUserId, bienId);
        return _repository.GetVues360Async(identityUserId, bienId, cancellationToken);
    }

    public async Task<ResultatAjoutVue360> AddVue360Async(string identityUserId, int bienId, ReadOnlyMemory<byte> content, string contentType, string label, string alternativeText, CancellationToken cancellationToken)
    {
        Validate(identityUserId, bienId);
        if (content.Length == 0) return new(StatutDepotMediaBrouillon.FichierInvalide);
        if (content.Length > _configuration.TailleVue360MaximumOctets) return new(StatutDepotMediaBrouillon.FichierTropVolumineux);
        string? extension = DetectImageExtension(content.Span, contentType);
        if (extension is null) return new(StatutDepotMediaBrouillon.FichierInvalide);

        IReadOnlyList<Vue360Brouillon>? current = await _repository.GetVues360Async(identityUserId, bienId, cancellationToken);
        if (current is null) return new(StatutDepotMediaBrouillon.BrouillonIntrouvable);
        if (current.Count >= _configuration.NombreVues360Maximum) return new(StatutDepotMediaBrouillon.LimiteAtteinte);

        string path = await _storage.SaveAsync(bienId, _configuration.RepertoireVues360, content, extension, cancellationToken);
        try
        {
            Vue360Brouillon vue = await _repository.AddVue360Async(identityUserId, bienId, path, label.Trim(), alternativeText.Trim(), cancellationToken);
            return new(StatutDepotMediaBrouillon.Ajoute, vue);
        }
        catch
        {
            await _storage.DeleteAsync(path, cancellationToken);
            throw;
        }
    }

    public async Task<bool> DeleteVue360Async(string identityUserId, int bienId, int vueId, CancellationToken cancellationToken)
    {
        Validate(identityUserId, bienId);
        if (vueId <= 0) throw new ArgumentOutOfRangeException(nameof(vueId));
        string? path = await _repository.DeleteVue360Async(identityUserId, bienId, vueId, cancellationToken);
        if (path is null) return false;
        await _storage.DeleteAsync(path, cancellationToken);
        return true;
    }

    public Task<bool> ReorderVues360Async(string identityUserId, int bienId, IReadOnlyList<int> vueIds, CancellationToken cancellationToken)
    {
        Validate(identityUserId, bienId);
        ArgumentNullException.ThrowIfNull(vueIds);
        if (vueIds.Count != vueIds.Distinct().Count() || vueIds.Any(id => id <= 0)) throw new ArgumentException("L’ordre des vues 360° est invalide.");
        return _repository.ReorderVues360Async(identityUserId, bienId, vueIds, cancellationToken);
    }

    public Task<FichierPebBrouillon?> GetPebAsync(string identityUserId, int bienId, CancellationToken cancellationToken)
    {
        Validate(identityUserId, bienId);
        return _repository.GetPebAsync(identityUserId, bienId, cancellationToken);
    }

    public async Task<ResultatDepotPeb> ReplacePebAsync(string identityUserId, int bienId, ReadOnlyMemory<byte> content, string contentType, CancellationToken cancellationToken)
    {
        Validate(identityUserId, bienId);
        if (content.Length == 0 || !contentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase) || content.Length < 5 || !content.Span[..5].SequenceEqual("%PDF-"u8)) return new(StatutDepotMediaBrouillon.FichierInvalide);
        if (content.Length > _configuration.TaillePebMaximumOctets) return new(StatutDepotMediaBrouillon.FichierTropVolumineux);

        string path = await _storage.SaveAsync(bienId, _configuration.RepertoirePeb, content, ".pdf", cancellationToken);
        (bool found, string? previousPath) = await _repository.ReplacePebAsync(identityUserId, bienId, path, cancellationToken);
        if (!found)
        {
            await _storage.DeleteAsync(path, cancellationToken);
            return new(StatutDepotMediaBrouillon.BrouillonIntrouvable);
        }
        if (previousPath is not null) await _storage.DeleteAsync(previousPath, cancellationToken);
        return new(StatutDepotMediaBrouillon.Ajoute, path);
    }

    public async Task<bool> DeletePebAsync(string identityUserId, int bienId, CancellationToken cancellationToken)
    {
        Validate(identityUserId, bienId);
        (bool found, string? previousPath) = await _repository.DeletePebAsync(identityUserId, bienId, cancellationToken);
        if (!found) return false;
        if (previousPath is not null) await _storage.DeleteAsync(previousPath, cancellationToken);
        return true;
    }

    private static void Validate(string identityUserId, int bienId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);
        if (bienId <= 0) throw new ArgumentOutOfRangeException(nameof(bienId));
    }

    private static string? DetectImageExtension(ReadOnlySpan<byte> content, string contentType)
    {
        if (contentType.Equals("image/jpeg", StringComparison.OrdinalIgnoreCase) && content.Length >= 3 && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF) return ".jpg";
        if (contentType.Equals("image/png", StringComparison.OrdinalIgnoreCase) && content.Length >= 8 && content[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return ".png";
        if (contentType.Equals("image/webp", StringComparison.OrdinalIgnoreCase) && content.Length >= 12 && content[..4].SequenceEqual("RIFF"u8) && content.Slice(8, 4).SequenceEqual("WEBP"u8)) return ".webp";
        return null;
    }
}
