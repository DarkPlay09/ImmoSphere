using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Gestion de l'abonnement de l'agence de l'agent gestionnaire connecté (UC26, US 26.7 + UC24).</summary>
public interface IAbonnementAgenceService
{
    /// <exception cref="Exceptions.AgenceManagerRequiredException">Si l'utilisateur n'est pas gestionnaire.</exception>
    /// <exception cref="Exceptions.AgenceNonRattacheeException">Si le gestionnaire n'a pas d'agence.</exception>
    Task<AbonnementAgence> GetAbonnementAsync(string identityUserId, CancellationToken cancellationToken);

    /// <summary>Formules disponibles avec leur limite d'annonces et le repérage de la formule active de l'agence.</summary>
    /// <exception cref="Exceptions.AgenceManagerRequiredException">Si l'utilisateur n'est pas gestionnaire.</exception>
    /// <exception cref="Exceptions.AgenceNonRattacheeException">Si le gestionnaire n'a pas d'agence.</exception>
    Task<IReadOnlyList<FormuleAbonnementDisponible>> GetFormulesAsync(string identityUserId, CancellationToken cancellationToken);

    /// <summary>Résilie la souscription active de l'agence et renvoie son état mis à jour.</summary>
    /// <exception cref="Exceptions.AgenceManagerRequiredException">Si l'utilisateur n'est pas gestionnaire.</exception>
    /// <exception cref="Exceptions.AgenceNonRattacheeException">Si le gestionnaire n'a pas d'agence.</exception>
    /// <exception cref="Exceptions.AbonnementDejaResilieException">Si l'abonnement est déjà résilié.</exception>
    /// <exception cref="Exceptions.AucunAbonnementActifException">Si l'agence n'a aucun abonnement actif.</exception>
    Task<AbonnementAgence> ResilierAbonnementAsync(string identityUserId, CancellationToken cancellationToken);
}
