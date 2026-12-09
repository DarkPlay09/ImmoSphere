using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence.Entities;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Filtre unique des annonces qui comptent dans le quota (A2) : uniquement les annonces publiées et actives.
/// Les brouillons, les biens vendus/loués et les annonces archivées sont exclus.
/// </summary>
internal static class AnnoncesActivesQuotaQuery
{
    internal static IQueryable<BienEntity> AnnoncesPublieesActives(IQueryable<BienEntity> biens) =>
        biens.Where(b => b.StatutPublication == StatutAnnonce.Publiee
            && (b.EtatVente == null
                || (b.EtatVente.Libelle != EtatsCommerciauxBien.Vendu
                    && b.EtatVente.Libelle != EtatsCommerciauxBien.Loue
                    && b.EtatVente.Libelle != RegleAbonnementAgence.EtatVenteArchive)));
}
