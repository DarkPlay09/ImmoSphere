using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Avis clients de l'agence de l'agent gestionnaire connecté (UC26, US 26.6).</summary>
public interface IAvisGestionAgenceService
{
    /// <summary>Résumé de tous les avis de l'agence et une page des avis qui correspondent à la recherche.</summary>
    /// <exception cref="Exceptions.AgenceManagerRequiredException">Si l'utilisateur n'est pas gestionnaire.</exception>
    /// <exception cref="Exceptions.AgenceNonRattacheeException">Si le gestionnaire n'a pas d'agence.</exception>
    /// <exception cref="Exceptions.PaginationAvisInvalideException">Si la page ou sa taille est hors limites.</exception>
    /// <exception cref="Exceptions.ProfilAgenceInvalideException">Si la recherche est trop longue.</exception>
    Task<PageAvisGestionAgence> GetAvisAsync(
        string identityUserId,
        string? recherche,
        int page,
        int taillePage,
        CancellationToken cancellationToken);
}
