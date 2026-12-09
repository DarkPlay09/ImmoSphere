using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Domain.Repository;

public interface INotaryAssociationRepository
{
    Task<IReadOnlyList<NotaryAssociationRequestSummary>> GetReceivedRequestsAsync(string identityUserId);

    Task<NotaryAssociationReceipt> CreateAsync(string identityUserId, string notaryId, int bienId, string? message);
}
