using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Repository;

public interface IAgencyRequestRepository
{
    Task<AgencyRequestStatus> GetStatusAsync(string userId, CancellationToken ct);
    Task<AgencyRequestStatus> SubmitAsync(string userId, AgencyRequest request, CancellationToken ct);
}
