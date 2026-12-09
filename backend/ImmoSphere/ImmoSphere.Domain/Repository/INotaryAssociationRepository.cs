using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Domain.Repository;

public interface INotaryAssociationRepository
{
    Task<IReadOnlyList<NotaryAssociationRequestSummary>> GetReceivedRequestsAsync(string identityUserId);

    Task<NotaryAssociationRequestDetail> GetRequestDetailAsync(string identityUserId, Guid requestId);

    Task UpdateStatusAsync(string identityUserId, Guid requestId, int statusId);

    Task<NotaryAssociationReceipt> CreateAsync(string identityUserId, string notaryId, int bienId, string? message);
}
