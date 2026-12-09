using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public class NotaryAssociationService : INotaryAssociationService
{
    private const int MaxMessageLength = 1000;
    private readonly INotaryAssociationRepository _repository;

    public NotaryAssociationService(INotaryAssociationRepository repository)
    {
        _repository = repository;
    }

    public async Task<NotaryAssociationRequests> GetReceivedRequestsAsync(string identityUserId)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            throw new UnauthorizedAccessException("Session invalide.");

        var requests = await _repository.GetReceivedRequestsAsync(identityUserId);
        var counts = new NotaryAssociationRequestCounts(
            requests.Count(r => r.Status == "pending"),
            requests.Count(r => r.Status == "accepted"),
            requests.Count(r => r.Status == "refused"));

        return new NotaryAssociationRequests(counts, requests);
    }

    public async Task<NotaryAssociationReceipt> CreateAsync(string identityUserId, string notaryId,
        int bienId, string? message)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            throw new UnauthorizedAccessException("Session invalide.");
        if (string.IsNullOrWhiteSpace(notaryId) || bienId <= 0)
            throw new ArgumentException("Identifiant du notaire ou du bien invalide.");
        if (identityUserId == notaryId.Trim())
            throw new ArgumentException("Vous ne pouvez pas vous envoyer une demande.");
        if (message is { Length: > MaxMessageLength } || message?.Contains('\0') == true)
            throw new ArgumentException("Le message est invalide ou dépasse 1000 caractères.");

        return await _repository.CreateAsync(identityUserId, notaryId.Trim(), bienId,
            string.IsNullOrWhiteSpace(message) ? null : message.Trim());
    }
}
