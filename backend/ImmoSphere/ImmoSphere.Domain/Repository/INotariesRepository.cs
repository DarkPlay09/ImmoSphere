using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Domain.Repository;

public interface INotariesRepository
{
    Task<IReadOnlyList<Notary>> GetAllNotariesAsync();
    Task<IReadOnlyList<Notary>> SearchNotariesAsync(string? name, string? city, string? province);
}
