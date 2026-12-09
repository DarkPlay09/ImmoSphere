using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Repository;

/// <summary>Accès aux données pour la modération des annonces signalées (UC 33).</summary>
public interface IModerationAnnoncesRepository
{
    Task<PageAnnoncesSignalees> ListAsync(
        RechercheAnnoncesSignalees recherche,
        CancellationToken cancellationToken = default);

    Task<AnnonceSignaleeDetail?> GetDetailAsync(
        int bienId,
        CancellationToken cancellationToken = default);

    Task<SortieRetraitAnnonce> RetirerAnnonceAsync(
        int bienId,
        int adminId,
        string motif,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default);
}
