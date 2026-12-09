using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Domain.Repository;

public interface INotaryCaseRepository
{
    Task<IReadOnlyList<NotaryCase>> GetCasesAsync(string identityUserId, string? clientId = null, Guid? caseId = null);
    Task<int> CountPendingRequestsAsync(string identityUserId);
    Task<NotaryCaseFile> GetDocumentAsync(string identityUserId, Guid caseId, string documentId);
}
