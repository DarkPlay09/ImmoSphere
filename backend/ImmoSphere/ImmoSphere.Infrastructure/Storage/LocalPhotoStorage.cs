using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;

namespace ImmoSphere.Infrastructure.Storage;

public sealed class LocalPhotoStorage : IPhotoStorage
{
    private readonly string _webRoot;
    private readonly string _relativeRoot;

    public LocalPhotoStorage(
        IWebHostEnvironment environment,
        ConfigurationAnnonces configuration)
    {
        _webRoot = environment.WebRootPath
            ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        _relativeRoot = configuration.RepertoirePhotos
            .Trim('/', '\\')
            .Replace('\\', '/');
    }

    public async Task<string> SaveAsync(
        int bienId,
        ReadOnlyMemory<byte> content,
        string extension,
        CancellationToken cancellationToken)
    {
        string relativeDirectory = $"{_relativeRoot}/{bienId}";
        string directory = Path.Combine(
            _webRoot,
            relativeDirectory.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(directory);

        string fileName = $"{Guid.NewGuid():N}{extension}";
        string fullPath = Path.Combine(directory, fileName);
        await File.WriteAllBytesAsync(
            fullPath,
            content.ToArray(),
            cancellationToken);
        return $"/{relativeDirectory}/{fileName}";
    }

    public Stream OpenRead(string path) =>
        new FileStream(ResolvePhotoPath(path), FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 4096, useAsync: true);

    public Task DeleteAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string fullPath = ResolvePhotoPath(path);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string ResolvePhotoPath(string path)
    {
        string relative = path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        string fullPath = Path.GetFullPath(Path.Combine(_webRoot, relative));
        string root = Path.GetFullPath(_webRoot)
            .TrimEnd(Path.DirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        if (!fullPath.StartsWith(root, comparison) || fullPath.Length == root.Length)
        {
            throw new InvalidOperationException("Chemin de photo invalide.");
        }

        return fullPath;
    }
}
