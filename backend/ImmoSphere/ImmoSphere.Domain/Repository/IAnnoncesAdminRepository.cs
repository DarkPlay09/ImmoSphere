using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Repository;

/// <summary>Lecture paginée et filtrée de toutes les annonces pour l'espace administrateur (KAN-450).</summary>
public interface IAnnoncesAdminRepository
{
    Task<PageAnnoncesAdmin> ListAsync(
        RechercheAnnoncesAdmin recherche,
        CancellationToken cancellationToken = default);
}
