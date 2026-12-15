using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Repository;

public interface IBienPhotoRepository
{
    Task<string?> GetDraftPhotoPathAsync(
        string identityUserId,
        int bienId,
        int photoId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PhotoBrouillon>?> GetAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken);

    Task<PhotoBrouillon> AddAsync(
        string identityUserId,
        int bienId,
        string path,
        string alternativeText,
        CancellationToken cancellationToken,
        bool estRetoucheeParIa);

    Task<string?> DeleteAsync(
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
