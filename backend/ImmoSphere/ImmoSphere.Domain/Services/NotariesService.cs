using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Exceptions.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public class NotariesService : INotariesService
{
    private const int MaxSearchLength = 100;
    private readonly INotariesRepository _repository;

    public NotariesService(INotariesRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<Notary>> GetAllNotariesAsync(CancellationToken cancellationToken = default)
        => _repository.GetAllNotariesAsync(cancellationToken);

    public async Task<IReadOnlyList<Notary>> SearchNotariesAsync(string? name, string? city,
        string? province, CancellationToken cancellationToken = default)
    {
        name = ValidateSearchTerm(name);
        city = ValidateSearchTerm(city);
        province = ValidateSearchTerm(province);

        return await _repository.SearchNotariesAsync(name, city, province, cancellationToken);
    }

    private static string? ValidateSearchTerm(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        value = value.Trim();
        if (value.Length > MaxSearchLength)
            throw new RechercheTropLongueException(MaxSearchLength);

        if (value.Contains('\0'))
            throw new InvalidNotarySearchException("Un critère de recherche contient un caractère invalide.");

        return value;
    }
}
