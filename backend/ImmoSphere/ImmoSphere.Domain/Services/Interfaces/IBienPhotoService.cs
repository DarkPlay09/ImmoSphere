using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface IBienPhotoService
{
    Task<IReadOnlyList<PhotoBrouillon>?> GetAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken);

    Task<ResultatAjoutPhotoBrouillon> AddAsync(
        string identityUserId,
        int bienId,
        ReadOnlyMemory<byte> content,
        string contentType,
        string alternativeText,
        CancellationToken cancellationToken,
        bool estRetoucheeParIa = false);

    Task<bool> DeleteAsync(
        string identityUserId,
        int bienId,
        int photoId,
        CancellationToken cancellationToken);

    Task<bool> RenameAsync(
        string identityUserId,
        int bienId,
        int photoId,
        string alternativeText,
        CancellationToken cancellationToken);

    Task<bool> ReorderAsync(
        string identityUserId,
        int bienId,
        IReadOnlyList<int> photoIds,
        CancellationToken cancellationToken);

    Task<bool> SetMainAsync(
        string identityUserId,
        int bienId,
        int photoId,
        CancellationToken cancellationToken);
}
