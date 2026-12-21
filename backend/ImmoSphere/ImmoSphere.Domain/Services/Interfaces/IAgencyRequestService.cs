using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface IAgencyRequestService
{
    Task<AgencyRequestStatus> GetStatusAsync(string userId, CancellationToken ct);
    Task<AgencyRequestStatus> SubmitAsync(string userId, string accountEmail, AgencyRequest request,
        CancellationToken ct);
}
