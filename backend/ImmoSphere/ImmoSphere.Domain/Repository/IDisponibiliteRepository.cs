using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Infrastructure.Repositories;

public interface IDisponibiliteRepository
{
    Task<bool> IsPublishedBienAsync(int bienId, CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<CreneauVisite>> GetDisponibilitesLibresAsync(int bienId, DateTimeOffset maintenant, CancellationToken cancellationToken = default);
}