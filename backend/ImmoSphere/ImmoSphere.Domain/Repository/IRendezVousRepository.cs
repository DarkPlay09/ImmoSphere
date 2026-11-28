using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Repository;

public interface IRendezVousRepository
{
    Task<ResultatCreationRendezVous> CreateAsync(
        string identityUserId,
        int bienID,
        int disponibiliteId,
        CancellationToken cancellationToken = default);
}