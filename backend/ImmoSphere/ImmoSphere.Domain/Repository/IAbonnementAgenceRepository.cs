using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Repository;

/// <summary>Lecture et résiliation de l'abonnement d'une agence (UC26, US 26.7 + UC24).</summary>
public interface IAbonnementAgenceRepository
{
    /// <summary>
    /// Souscription active à la date donnée d'un membre de l'agence (celle qui se termine le plus tard),
    /// <c>null</c> s'il n'y en a aucune.
    /// </summary>
    Task<SouscriptionAgence?> FindSouscriptionActiveAsync(int agenceId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>
    /// Souscription résiliée (<see cref="RegleAbonnementAgence.StatutAnnule"/>) couvrant encore la date donnée
    /// pour un membre de l'agence, <c>null</c> s'il n'y en a aucune.
    /// </summary>
    Task<SouscriptionAgence?> FindSouscriptionResilieeAsync(int agenceId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>Annonces publiées par les membres de l'agence et agents rattachés, comptés par la base.</summary>
    Task<CapacitesAgence> GetCapacitesAsync(int agenceId, CancellationToken cancellationToken);

    /// <summary>Formules disponibles en base (table <c>abonnement</c>).</summary>
    Task<IReadOnlyList<FormuleAbonnement>> GetFormulesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Résilie de façon atomique la souscription active choisie selon la même règle que la lecture.
    /// </summary>
    Task<ResultatResiliationSouscription> ResilierSouscriptionActiveAsync(int agenceId, DateOnly date, CancellationToken cancellationToken);
}
