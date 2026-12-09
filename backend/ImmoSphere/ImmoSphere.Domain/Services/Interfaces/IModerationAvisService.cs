using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Modération des avis signalés (UC 34, US 34.1 à 34.3).</summary>
public interface IModerationAvisService
{
    Task<PageAvisSignales> ListAsync(
        string currentIdentityUserId,
        string? recherche,
        string? statut,
        int page,
        int taillePage,
        CancellationToken cancellationToken = default);

    Task<AvisSignaleDetail> GetDetailAsync(
        string currentIdentityUserId,
        int avisId,
        CancellationToken cancellationToken = default);

    Task<ResultatSuppressionAvis> SupprimerAvisAsync(
        string currentIdentityUserId,
        int avisId,
        string? motif,
        CancellationToken cancellationToken = default);
}
