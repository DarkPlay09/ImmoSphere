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

    /// <summary>Formule du catalogue avec son prix, <c>null</c> si elle n'existe pas.</summary>
    Task<FormuleAbonnement?> FindFormuleAsync(int formuleId, CancellationToken cancellationToken);

    /// <summary>
    /// Crée la souscription active si aucune souscription active de l'agence ne couvre déjà sa date de début.
    /// Atomique : de deux demandes simultanées pour la même agence, une seule crée la souscription.
    /// </summary>
    /// <returns><c>false</c> si une souscription active existe déjà.</returns>
    Task<bool> CreerSouscriptionSiAucuneActiveAsync(NouvelleSouscription souscription, CancellationToken cancellationToken);

    /// <summary>Souscription active à la date donnée (même choix que la lecture), avec sa formule ; <c>null</c> s'il n'y en a aucune.</summary>
    Task<SouscriptionARenouveler?> FindSouscriptionARenouvelerAsync(int agenceId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>
    /// Reporte la date de fin d'une souscription encore active dont la date de fin n'a pas changé depuis sa lecture.
    /// </summary>
    /// <returns><c>false</c> si la souscription a été renouvelée ou résiliée entre-temps.</returns>
    Task<bool> ProlongerSouscriptionAsync(
        int souscriptionId,
        DateOnly dateFinLue,
        DateOnly nouvelleDateFin,
        CancellationToken cancellationToken);
}
