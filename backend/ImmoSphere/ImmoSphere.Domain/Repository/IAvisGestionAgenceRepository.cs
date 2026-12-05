using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Repository;

/// <summary>Avis notés reçus par les agents d'une agence, recherchés et répondus par son gestionnaire (UC26 + UC23).</summary>
public interface IAvisGestionAgenceRepository
{
    /// <summary>
    /// Filtre, compte et pagine en base, du plus récent au plus ancien (puis par identifiant décroissant),
    /// avec le bien de la vente évaluée et la réponse officielle éventuelle.
    /// Le nom de l'auteur n'est exposé que sous la forme « Prénom N. ».
    /// </summary>
    Task<ResultatRechercheAvis> RechercherAsync(
        int agenceId,
        RechercheAvisAgence recherche,
        CancellationToken cancellationToken);

    /// <summary>Nombre d'avis notés de l'agence qui possèdent déjà une réponse officielle.</summary>
    Task<int> CompterAvisRepondusAsync(int agenceId, CancellationToken cancellationToken);

    /// <summary>
    /// Publie la réponse officielle sur un avis de l'agence. L'unicité est garantie par la base.
    /// </summary>
    /// <exception cref="Exceptions.AvisAgenceIntrouvableException">Si l'avis n'existe pas ou n'est pas à l'agence.</exception>
    /// <exception cref="Exceptions.AvisDejaReponduException">Si l'avis a déjà reçu une réponse.</exception>
    Task<ReponseAvis> PublierReponseAsync(
        int agenceId,
        int avisId,
        string identityUserId,
        string texte,
        DateTime datePublicationUtc,
        CancellationToken cancellationToken);

    /// <summary>Modifie la réponse officielle existante sur un avis de l'agence.</summary>
    /// <exception cref="Exceptions.AvisAgenceIntrouvableException">Si l'avis n'existe pas ou n'est pas à l'agence.</exception>
    /// <exception cref="Exceptions.ReponseAvisIntrouvableException">Si l'avis n'a pas encore de réponse.</exception>
    Task<ReponseAvis> ModifierReponseAsync(
        int agenceId,
        int avisId,
        string identityUserId,
        string texte,
        DateTime dateModificationUtc,
        CancellationToken cancellationToken);
}
