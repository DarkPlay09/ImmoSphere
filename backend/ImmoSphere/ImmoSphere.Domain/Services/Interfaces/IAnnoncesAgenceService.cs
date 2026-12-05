using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Annonces de l'agence de l'agent gestionnaire connecté (UC26, US 26.3).</summary>
public interface IAnnoncesAgenceService
{
    Task<PageAnnoncesAgence> ListAnnoncesAsync(
        string identityUserId,
        FiltresAnnoncesAgence filtres,
        CancellationToken cancellationToken);
}
