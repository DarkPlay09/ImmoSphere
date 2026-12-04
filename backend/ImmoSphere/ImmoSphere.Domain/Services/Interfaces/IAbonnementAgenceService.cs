using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Abonnement de l'agence de l'agent gestionnaire connecté (UC26, US 26.7), en consultation seule.</summary>
public interface IAbonnementAgenceService
{
    /// <exception cref="Exceptions.AgenceManagerRequiredException">Si l'utilisateur n'est pas gestionnaire.</exception>
    /// <exception cref="Exceptions.AgenceNonRattacheeException">Si le gestionnaire n'a pas d'agence.</exception>
    Task<AbonnementAgence> GetAbonnementAsync(string identityUserId, CancellationToken cancellationToken);
}
