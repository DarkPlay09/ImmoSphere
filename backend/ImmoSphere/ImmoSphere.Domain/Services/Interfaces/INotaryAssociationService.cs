using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface INotaryAssociationService
{
    Task<NotaryAssociationRequests> GetReceivedRequestsAsync(string identityUserId);

    Task<NotaryAssociationReceipt> CreateAsync(string identityUserId, string notaryId, int bienId, string? message);
}
