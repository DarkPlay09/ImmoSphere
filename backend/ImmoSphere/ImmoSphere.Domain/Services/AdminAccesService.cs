using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>Vérifie en base que l'utilisateur connecté possède activement le rôle Administrateur.</summary>
public sealed class AdminAccesService : IAdminAccesService
{
    private readonly IAdminAccesRepository _repository;

    public AdminAccesService(IAdminAccesRepository repository)
    {
        _repository = repository;
    }

    public async Task<AccesAdministrateur> ExigerAccesAsync(string identityUserId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            throw new AdminRequiredException();
        }

        return await _repository.FindAccesAsync(identityUserId, cancellationToken)
            ?? throw new AdminRequiredException();
    }
}
