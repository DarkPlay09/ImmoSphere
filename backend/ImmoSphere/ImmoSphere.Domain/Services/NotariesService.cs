using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public class NotariesService : INotariesService
{
    private readonly INotariesRepository _repository;

    public NotariesService(INotariesRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<Notary>> GetAllNotariesAsync(CancellationToken cancellationToken = default)
        => _repository.GetAllNotariesAsync(cancellationToken);
}
