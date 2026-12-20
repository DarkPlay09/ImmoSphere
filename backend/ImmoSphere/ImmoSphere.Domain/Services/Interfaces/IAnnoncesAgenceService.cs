using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Annonces de l'agence de l'agent gestionnaire connecté (UC26, US 26.3).</summary>
public interface IAnnoncesAgenceService
{
    Task<PageAnnoncesAgence> ListAnnoncesAsync(
        string identityUserId,
        FiltresAnnoncesAgence filtres,
        CancellationToken cancellationToken);

    /// <summary>Change l'agent responsable d'une annonce de l'agence (gestionnaire uniquement).</summary>
    Task<StatutReattributionAnnonceAgence> ReattribuerAgentAsync(
        string identityUserId,
        int bienId,
        int nouvelAgentId,
        CancellationToken cancellationToken);

    /// <summary>Annule la vente d'un bien vendu de l'agence (gestionnaire uniquement).</summary>
    Task<StatutAnnulationVenteAgence> AnnulerVenteAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken);
}
