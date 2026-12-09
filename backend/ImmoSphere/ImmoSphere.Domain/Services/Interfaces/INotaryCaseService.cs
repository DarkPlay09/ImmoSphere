using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface INotaryCaseService
{
    Task<IReadOnlyList<NotaryCase>> GetCasesAsync(string identityUserId);
    Task<IReadOnlyList<NotaryCase>> GetClientCasesAsync(string identityUserId, string clientId);
    Task<NotaryCase> GetCaseAsync(string identityUserId, Guid caseId);
    Task<int> CountPendingRequestsAsync(string identityUserId);
    Task<NotaryCaseFile> GetDocumentAsync(string identityUserId, Guid caseId, string documentId);
}
