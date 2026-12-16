using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Repository;

public interface IHistoriqueConsultationBienRepository
{
    Task<int?> FindUtilisateurIdAsync(
        string identityUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConsultationBien>> GetRecentAsync(
        int utilisateurId,
        int maxCount,
        CancellationToken cancellationToken = default);

    Task<bool> RecordAsync(
        int utilisateurId,
        int bienId,
        int maxCount,
        CancellationToken cancellationToken = default);

    Task ClearAsync(
        int utilisateurId,
        CancellationToken cancellationToken = default);
}