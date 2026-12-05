using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Avis clients et réponses officielles de l'agence du gestionnaire connecté (UC26, US 26.6 + UC23).</summary>
public interface IAvisGestionAgenceService
{
    /// <summary>Résumé, engagement de tous les avis de l'agence et une page des avis filtrés.</summary>
    /// <exception cref="Exceptions.AgenceManagerRequiredException">Si l'utilisateur n'est pas gestionnaire.</exception>
    /// <exception cref="Exceptions.AgenceNonRattacheeException">Si le gestionnaire n'a pas d'agence.</exception>
    /// <exception cref="Exceptions.PaginationAvisInvalideException">Si la page ou sa taille est hors limites.</exception>
    /// <exception cref="Exceptions.ProfilAgenceInvalideException">Si la recherche est trop longue ou le statut inconnu.</exception>
    Task<PageAvisGestionAgence> GetAvisAsync(
        string identityUserId,
        string? recherche,
        string? statut,
        int page,
        int taillePage,
        CancellationToken cancellationToken);

    /// <summary>Publie l'unique réponse officielle de l'agence sous un de ses avis.</summary>
    /// <exception cref="Exceptions.AgenceManagerRequiredException">Si l'utilisateur n'est pas gestionnaire.</exception>
    /// <exception cref="Exceptions.AgenceNonRattacheeException">Si le gestionnaire n'a pas d'agence.</exception>
    /// <exception cref="Exceptions.ReponseAvisInvalideException">Si le texte est vide ou dépasse 1 000 caractères.</exception>
    /// <exception cref="Exceptions.AvisAgenceIntrouvableException">Si l'avis n'existe pas ou appartient à une autre agence.</exception>
    /// <exception cref="Exceptions.AvisDejaReponduException">Si l'avis a déjà une réponse officielle.</exception>
    Task<ReponseAvis> PublierReponseAsync(
        string identityUserId,
        int avisId,
        string? texte,
        CancellationToken cancellationToken);

    /// <summary>Modifie la réponse officielle existante sur un avis de l'agence.</summary>
    /// <exception cref="Exceptions.AgenceManagerRequiredException">Si l'utilisateur n'est pas gestionnaire.</exception>
    /// <exception cref="Exceptions.AgenceNonRattacheeException">Si le gestionnaire n'a pas d'agence.</exception>
    /// <exception cref="Exceptions.ReponseAvisInvalideException">Si le texte est vide ou dépasse 1 000 caractères.</exception>
    /// <exception cref="Exceptions.AvisAgenceIntrouvableException">Si l'avis n'existe pas ou appartient à une autre agence.</exception>
    /// <exception cref="Exceptions.ReponseAvisIntrouvableException">Si l'avis n'a pas encore de réponse.</exception>
    Task<ReponseAvis> ModifierReponseAsync(
        string identityUserId,
        int avisId,
        string? texte,
        CancellationToken cancellationToken);
}
