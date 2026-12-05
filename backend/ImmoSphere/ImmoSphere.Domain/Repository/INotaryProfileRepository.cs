using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Domain.Repository;

public interface INotaryProfileRepository
{
    Task<NotaryProfileState?> GetAsync(string userId);
    Task<IReadOnlyList<NotaryProvince>> GetProvincesAsync();
    Task<NotaryProfileState> SaveAsync(string userId, NotaryProfile profile);
    Task RequestVerificationAsync(string userId);
    Task<IReadOnlyList<NotaryVerificationRequest>> GetRequestsAsync();
    Task DecideAsync(int notaryId, Guid requestId, bool approved);
}
