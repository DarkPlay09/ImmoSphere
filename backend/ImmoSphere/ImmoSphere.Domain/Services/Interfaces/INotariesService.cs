using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface INotariesService
{
    Task<IReadOnlyList<Notary>> GetAllNotariesAsync();
    Task<IReadOnlyList<Notary>> SearchNotariesAsync(string? name, string? city, string? province);
}
