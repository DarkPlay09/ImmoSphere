using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Repository;

public interface IBienMediaRepository
{
    Task<IReadOnlyList<Vue360Brouillon>?> GetVues360Async(string identityUserId, int bienId, CancellationToken cancellationToken);
    Task<Vue360Brouillon> AddVue360Async(string identityUserId, int bienId, string path, string label, string alternativeText, CancellationToken cancellationToken);
    Task<bool> RenameVue360Async(string identityUserId, int bienId, int vueId, string label, CancellationToken cancellationToken);
    Task<string?> DeleteVue360Async(string identityUserId, int bienId, int vueId, CancellationToken cancellationToken);
    Task<bool> ReorderVues360Async(string identityUserId, int bienId, IReadOnlyList<int> vueIds, CancellationToken cancellationToken);
    Task<FichierPebBrouillon?> GetPebAsync(string identityUserId, int bienId, CancellationToken cancellationToken);
    Task<(bool Found, string? PreviousPath)> ReplacePebAsync(string identityUserId, int bienId, string path, CancellationToken cancellationToken);
    Task<(bool Found, string? PreviousPath)> DeletePebAsync(string identityUserId, int bienId, CancellationToken cancellationToken);
    Task<IReadOnlyList<DocumentAdditionnelBrouillon>?> GetDocumentsAdditionnelsAsync(string identityUserId, int bienId, CancellationToken cancellationToken);
    Task<DocumentAdditionnelBrouillon> AddDocumentAdditionnelAsync(string identityUserId, int bienId, string path, string name, string contentType, long size, CancellationToken cancellationToken);
    Task<string?> DeleteDocumentAdditionnelAsync(string identityUserId, int bienId, int documentId, CancellationToken cancellationToken);
}
