using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Repository;

/// <summary>Compteurs et signalements récents de la modération pour le tableau de bord administrateur.</summary>
public interface ITableauDeBordAdminRepository
{
    /// <summary>Compteurs de modération ; <see cref="CompteursAdmin.DemandesPro"/> est complété par le service.</summary>
    Task<CompteursAdmin> GetCompteursModerationAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SignalementRecent>> ListSignalementsRecentsAsync(int nombre, CancellationToken cancellationToken = default);
}
