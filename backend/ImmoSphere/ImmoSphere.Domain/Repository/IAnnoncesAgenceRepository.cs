using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Repository;

/// <summary>Lecture des annonces des agents d'une agence (UC26, US 26.3).</summary>
public interface IAnnoncesAgenceRepository
{
    /// <summary>Vrai si l'utilisateur est un agent de l'agence (même définition que la page Équipe).</summary>
    Task<bool> IsAgentOfAgenceAsync(int agenceId, int agentId, CancellationToken cancellationToken);

    /// <summary>
    /// Annonces dont l'annonceur est un agent de l'agence, filtrées, triées, comptées et paginées par la base.
    /// </summary>
    Task<PageAnnoncesAgence> ListAnnoncesAsync(
        ContexteAnnoncesAgence contexte,
        RechercheAnnoncesAgence recherche,
        CancellationToken cancellationToken);

    /// <summary>Réattribue une annonce de l'agence à un agent actif de la même agence.</summary>
    Task<StatutReattributionAnnonceAgence> ReattribuerAgentAsync(
        int agenceId,
        int bienId,
        int nouvelAgentId,
        CancellationToken cancellationToken);

    /// <summary>Annule la vente d'un bien vendu de l'agence : repasse à « Disponible » sans supprimer ventes ni avis.</summary>
    Task<StatutAnnulationVenteAgence> AnnulerVenteAsync(
        int agenceId,
        int bienId,
        int? auteurId,
        DateTime maintenantUtc,
        CancellationToken cancellationToken);
}
