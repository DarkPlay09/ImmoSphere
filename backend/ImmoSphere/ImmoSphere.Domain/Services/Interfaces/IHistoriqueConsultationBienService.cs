using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface IHistoriqueConsultationBienService
{
    Task<IReadOnlyList<ConsultationBien>> GetRecentAsync(
        string identityUserId,
        CancellationToken cancellationToken = default);

    Task RecordAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken = default);

    Task ClearAsync(
        string identityUserId,
        CancellationToken cancellationToken = default);
}