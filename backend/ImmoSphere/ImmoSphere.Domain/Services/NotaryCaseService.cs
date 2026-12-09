using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public class NotaryCaseService(INotaryCaseRepository repository) : INotaryCaseService
{
    public Task<IReadOnlyList<NotaryCase>> GetCasesAsync(string identityUserId) =>
        repository.GetCasesAsync(ValidateSession(identityUserId));

    public async Task<IReadOnlyList<NotaryCase>> GetClientCasesAsync(string identityUserId, string clientId)
    {
        ValidateSession(identityUserId);
        if (string.IsNullOrWhiteSpace(clientId)) throw new ArgumentException("Identifiant du client invalide.");
        var cases = await repository.GetCasesAsync(identityUserId, clientId);
        if (cases.Count == 0) throw new KeyNotFoundException("Client introuvable.");
        return cases;
    }

    public async Task<NotaryCase> GetCaseAsync(string identityUserId, Guid caseId)
    {
        ValidateSession(identityUserId);
        if (caseId == Guid.Empty) throw new ArgumentException("Identifiant du dossier invalide.");
        var cases = await repository.GetCasesAsync(identityUserId, caseId: caseId);
        return cases.SingleOrDefault() ?? throw new KeyNotFoundException("Dossier introuvable.");
    }

    public Task<int> CountPendingRequestsAsync(string identityUserId) =>
        repository.CountPendingRequestsAsync(ValidateSession(identityUserId));

    public Task<NotaryCaseFile> GetDocumentAsync(string identityUserId, Guid caseId, string documentId)
    {
        ValidateSession(identityUserId);
        if (caseId == Guid.Empty || string.IsNullOrWhiteSpace(documentId))
            throw new ArgumentException("Identifiant du dossier ou du document invalide.");
        return repository.GetDocumentAsync(identityUserId, caseId, documentId);
    }

    private static string ValidateSession(string identityUserId) =>
        string.IsNullOrWhiteSpace(identityUserId)
            ? throw new UnauthorizedAccessException("Session invalide.") : identityUserId;
}
