using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface INotaryAssociationService
{
    Task<NotaryAssociationRequests> GetReceivedRequestsAsync(string identityUserId);

    Task<NotaryAssociationRequestDetail> GetRequestDetailAsync(string identityUserId, Guid requestId);

    Task<NotaryAssociationRequests> UpdateStatusAsync(string identityUserId, Guid requestId, string? action);

    Task<NotaryAssociationReceipt> CreateAsync(string identityUserId, string notaryId, int bienId, string? message);
}
