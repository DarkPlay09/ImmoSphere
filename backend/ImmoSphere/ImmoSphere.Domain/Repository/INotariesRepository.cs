using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Domain.Repository;

public interface INotariesRepository
{
    Task<IReadOnlyList<Notary>> GetAllNotariesAsync(CancellationToken cancellationToken = default);
}
