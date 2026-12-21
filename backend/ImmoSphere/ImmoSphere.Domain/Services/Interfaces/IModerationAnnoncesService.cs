using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Modération des annonces signalées (UC 33, US 33.1 à 33.3).</summary>
public interface IModerationAnnoncesService
{
    Task<PageAnnoncesSignalees> ListAsync(
        string currentIdentityUserId,
        string? recherche,
        string? statut,
        int page,
        int taillePage,
        CancellationToken cancellationToken = default);

    Task<AnnonceSignaleeDetail> GetDetailAsync(
        string currentIdentityUserId,
        int bienId,
        CancellationToken cancellationToken = default);

    Task<DecisionModeration> RetirerAnnonceAsync(
        string currentIdentityUserId,
        int bienId,
        string? motif,
        CancellationToken cancellationToken = default);

    Task<ResultatRetraitAnnonceAdmin> RetirerAnnonceSansSignalementAsync(
        string currentIdentityUserId,
        int bienId,
        string? motif,
        CancellationToken cancellationToken = default);
}
