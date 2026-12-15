using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public sealed class BienPhotoService : IBienPhotoService
{
    private readonly IBienPhotoRepository _repository;
    private readonly IPhotoStorage _storage;
    private readonly ConfigurationAnnonces _configuration;

    public BienPhotoService(
        IBienPhotoRepository repository,
        IPhotoStorage storage,
        ConfigurationAnnonces configuration)
    {
        _repository = repository;
        _storage = storage;
        _configuration = configuration;
    }

    public Task<IReadOnlyList<PhotoBrouillon>?> GetAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken)
    {
        Validate(identityUserId, bienId);
        return _repository.GetAsync(identityUserId, bienId, cancellationToken);
    }

    public async Task<ResultatAjoutPhotoBrouillon> AddAsync(
        string identityUserId,
        int bienId,
        ReadOnlyMemory<byte> content,
        string contentType,
        string alternativeText,
        CancellationToken cancellationToken,
        bool estRetoucheeParIa = false)
    {
        Validate(identityUserId, bienId);

        if (content.Length == 0)
        {
            return new ResultatAjoutPhotoBrouillon(
                StatutAjoutPhotoBrouillon.FichierInvalide);
        }

        if (content.Length > _configuration.TaillePhotoMaximumOctets)
        {
            return new ResultatAjoutPhotoBrouillon(
                StatutAjoutPhotoBrouillon.FichierTropVolumineux);
        }

        string? extension = DetectExtension(content.Span, contentType);
        if (extension is null)
        {
            return new ResultatAjoutPhotoBrouillon(
                StatutAjoutPhotoBrouillon.FichierInvalide);
        }

        IReadOnlyList<PhotoBrouillon>? current = await _repository.GetAsync(
            identityUserId,
            bienId,
            cancellationToken);
        if (current is null)
        {
            return new ResultatAjoutPhotoBrouillon(
                StatutAjoutPhotoBrouillon.BrouillonIntrouvable);
        }

        if (!estRetoucheeParIa
            && current.Count(photo => !photo.EstRetoucheeParIa) >= _configuration.NombrePhotosMaximum)
        {
            return new ResultatAjoutPhotoBrouillon(
                StatutAjoutPhotoBrouillon.LimiteAtteinte);
        }

        string path = await _storage.SaveAsync(
            bienId,
            content,
            extension,
            cancellationToken);

        try
        {
            PhotoBrouillon photo = await _repository.AddAsync(
                identityUserId,
                bienId,
                path,
                alternativeText.Trim(),
                cancellationToken,
                estRetoucheeParIa);
            return new ResultatAjoutPhotoBrouillon(
                StatutAjoutPhotoBrouillon.Ajoutee,
                photo);
        }
        catch
        {
            await _storage.DeleteAsync(path, cancellationToken);
            throw;
        }
    }

    public async Task<bool> DeleteAsync(
        string identityUserId,
        int bienId,
        int photoId,
        CancellationToken cancellationToken)
    {
        Validate(identityUserId, bienId);
        if (photoId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(photoId));
        }

        string? path = await _repository.DeleteAsync(
            identityUserId,
            bienId,
            photoId,
            cancellationToken);
        if (path is null)
        {
            return false;
        }

        await _storage.DeleteAsync(path, cancellationToken);
        return true;
    }

    public Task<bool> RenameAsync(
        string identityUserId,
        int bienId,
        int photoId,
        string alternativeText,
        CancellationToken cancellationToken)
    {
        Validate(identityUserId, bienId);
        if (photoId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(photoId));
        }

        string label = alternativeText.Trim();
        if (label.Length == 0 || label.Length > 300)
        {
            throw new ArgumentException("Le nom de la photo doit contenir entre 1 et 300 caractères.", nameof(alternativeText));
        }

        return _repository.RenameAsync(
            identityUserId,
            bienId,
            photoId,
            label,
            cancellationToken);
    }

    public Task<bool> ReorderAsync(
        string identityUserId,
        int bienId,
        IReadOnlyList<int> photoIds,
        CancellationToken cancellationToken)
    {
        Validate(identityUserId, bienId);
        ArgumentNullException.ThrowIfNull(photoIds);
        if (photoIds.Count != photoIds.Distinct().Count()
            || photoIds.Any(id => id <= 0))
        {
            throw new ArgumentException("L’ordre des photos est invalide.");
        }

        return _repository.ReorderAsync(
            identityUserId,
            bienId,
            photoIds,
            cancellationToken);
    }

    public Task<bool> SetMainAsync(
        string identityUserId,
        int bienId,
        int photoId,
        CancellationToken cancellationToken)
    {
        Validate(identityUserId, bienId);
        if (photoId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(photoId));
        }

        return _repository.SetMainAsync(
            identityUserId,
            bienId,
            photoId,
            cancellationToken);
    }

    private static void Validate(string identityUserId, int bienId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);
        if (bienId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bienId));
        }
    }

    private static string? DetectExtension(
        ReadOnlySpan<byte> content,
        string contentType)
    {
        if (contentType.Equals("image/jpeg", StringComparison.OrdinalIgnoreCase)
            && content.Length >= 3
            && content[0] == 0xFF
            && content[1] == 0xD8
            && content[2] == 0xFF)
        {
            return ".jpg";
        }

        if (contentType.Equals("image/png", StringComparison.OrdinalIgnoreCase)
            && content.Length >= 8
            && content[..8].SequenceEqual(
                new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
        {
            return ".png";
        }

        if (contentType.Equals("image/webp", StringComparison.OrdinalIgnoreCase)
            && content.Length >= 12
            && content[..4].SequenceEqual("RIFF"u8)
            && content.Slice(8, 4).SequenceEqual("WEBP"u8))
        {
            return ".webp";
        }

        return null;
    }
}
