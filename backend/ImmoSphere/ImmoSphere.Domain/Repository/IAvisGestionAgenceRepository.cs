using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Repository;

/// <summary>Avis notés reçus par les agents d'une agence, recherchés par son gestionnaire (UC26, US 26.6).</summary>
public interface IAvisGestionAgenceRepository
{
    /// <summary>
    /// Filtre, compte et pagine en base, du plus récent au plus ancien (puis par identifiant décroissant),
    /// avec le bien de la vente évaluée. Le nom de l'auteur n'est exposé que sous la forme « Prénom N. ».
    /// </summary>
    Task<ResultatRechercheAvis> RechercherAsync(
        int agenceId,
        RechercheAvisAgence recherche,
        CancellationToken cancellationToken);
}
