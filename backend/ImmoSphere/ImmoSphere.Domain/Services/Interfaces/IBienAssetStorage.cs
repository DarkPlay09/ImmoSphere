namespace ImmoSphere.Domain.Services.Interfaces;

public interface IBienAssetStorage
{
    Task<string> SaveAsync(int bienId, string relativeRoot, ReadOnlyMemory<byte> content, string extension, CancellationToken cancellationToken);
    Task DeleteAsync(string path, CancellationToken cancellationToken);
}
