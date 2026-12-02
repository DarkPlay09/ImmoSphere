namespace ImmoSphere.Domain.Services.Interfaces;

public interface IPhotoStorage
{
    Task<string> SaveAsync(
        int bienId,
        ReadOnlyMemory<byte> content,
        string extension,
        CancellationToken cancellationToken);

    Task DeleteAsync(string path, CancellationToken cancellationToken);
}
