using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface INotariesService
{
    Task<IReadOnlyList<Notary>> GetAllNotariesAsync(CancellationToken cancellationToken = default);
}
