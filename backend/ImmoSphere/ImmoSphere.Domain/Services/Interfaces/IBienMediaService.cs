using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface IBienMediaService
{
    Task<IReadOnlyList<Vue360Brouillon>?> GetVues360Async(string identityUserId, int bienId, CancellationToken cancellationToken);
    Task<ResultatAjoutVue360> AddVue360Async(string identityUserId, int bienId, ReadOnlyMemory<byte> content, string contentType, string label, string alternativeText, CancellationToken cancellationToken);
    Task<bool> RenameVue360Async(string identityUserId, int bienId, int vueId, string label, CancellationToken cancellationToken);
    Task<bool> DeleteVue360Async(string identityUserId, int bienId, int vueId, CancellationToken cancellationToken);
    Task<bool> ReorderVues360Async(string identityUserId, int bienId, IReadOnlyList<int> vueIds, CancellationToken cancellationToken);
    Task<FichierPebBrouillon?> GetPebAsync(string identityUserId, int bienId, CancellationToken cancellationToken);
    Task<ResultatDepotPeb> ReplacePebAsync(string identityUserId, int bienId, ReadOnlyMemory<byte> content, string contentType, CancellationToken cancellationToken);
    Task<bool> DeletePebAsync(string identityUserId, int bienId, CancellationToken cancellationToken);
    Task<IReadOnlyList<DocumentAdditionnelBrouillon>?> GetDocumentsAdditionnelsAsync(string identityUserId, int bienId, CancellationToken cancellationToken);
    Task<ResultatAjoutDocumentAdditionnel> AddDocumentAdditionnelAsync(string identityUserId, int bienId, ReadOnlyMemory<byte> content, string contentType, string fileName, CancellationToken cancellationToken);
    Task<bool> DeleteDocumentAdditionnelAsync(string identityUserId, int bienId, int documentId, CancellationToken cancellationToken);
}
