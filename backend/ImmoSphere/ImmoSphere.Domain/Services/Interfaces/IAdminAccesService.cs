using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Contrôle l'accès à l'espace administrateur pour tout endpoint <c>/api/admin/...</c>.</summary>
public interface IAdminAccesService
{
    Task<AccesAdministrateur> ExigerAccesAsync(string identityUserId, CancellationToken cancellationToken);
}
