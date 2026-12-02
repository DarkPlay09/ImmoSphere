using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;

namespace ImmoSphere.Infrastructure.Storage;

public sealed class LocalBienAssetStorage : IBienAssetStorage
{
    private readonly string _webRoot;

    public LocalBienAssetStorage(IWebHostEnvironment environment)
    {
        _webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
    }

    public async Task<string> SaveAsync(int bienId, string relativeRoot, ReadOnlyMemory<byte> content, string extension, CancellationToken cancellationToken)
    {
        string normalizedRoot = relativeRoot.Trim('/', '\\').Replace('\\', '/');
        string relativeDirectory = $"{normalizedRoot}/{bienId}";
        string directory = ResolvePath(relativeDirectory);
        Directory.CreateDirectory(directory);
        string fileName = $"{Guid.NewGuid():N}{extension}";
        await File.WriteAllBytesAsync(Path.Combine(directory, fileName), content.ToArray(), cancellationToken);
        return $"/{relativeDirectory}/{fileName}";
    }

    public Task DeleteAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string fullPath = ResolvePath(path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(fullPath)) File.Delete(fullPath);
        return Task.CompletedTask;
    }

    private string ResolvePath(string relativePath)
    {
        string fullPath = Path.GetFullPath(Path.Combine(_webRoot, relativePath));
        string root = Path.GetFullPath(_webRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Chemin de fichier invalide.");
        return fullPath;
    }
}
