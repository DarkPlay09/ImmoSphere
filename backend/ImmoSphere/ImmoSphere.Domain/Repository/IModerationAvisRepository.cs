using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Repository;

/// <summary>Accès aux données pour la modération des avis signalés (UC 34).</summary>
public interface IModerationAvisRepository
{
    Task<PageAvisSignales> ListAsync(
        RechercheAvisSignales recherche,
        CancellationToken cancellationToken = default);

    Task<AvisSignaleDetail?> GetDetailAsync(
        int avisId,
        CancellationToken cancellationToken = default);

    Task<SortieSuppressionAvis> SupprimerAvisAsync(
        int avisId,
        int adminId,
        string motif,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default);
}
