using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Consultation de toutes les annonces et suppression directe par un administrateur (KAN-450).</summary>
public interface IAnnoncesAdminService
{
    Task<PageAnnoncesAdmin> ListAsync(
        string currentIdentityUserId,
        FiltresAnnoncesAdmin filtres,
        CancellationToken cancellationToken = default);

    Task<DecisionModeration> SupprimerAnnonceAsync(
        string currentIdentityUserId,
        int bienId,
        string? motif,
        CancellationToken cancellationToken = default);
}
