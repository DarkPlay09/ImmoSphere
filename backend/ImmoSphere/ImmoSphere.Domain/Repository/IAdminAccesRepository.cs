using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Repository;

/// <summary>Vérifie en base qu'un compte Identity possède activement le rôle Administrateur.</summary>
public interface IAdminAccesRepository
{
    Task<AccesAdministrateur?> FindAccesAsync(string identityUserId, CancellationToken cancellationToken);
}
