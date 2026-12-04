using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Repository;

/// <summary>Lecture de l'abonnement et de l'utilisation d'une agence (UC26, US 26.7).</summary>
public interface IAbonnementAgenceRepository
{
    /// <summary>
    /// Souscription active à la date donnée d'un membre de l'agence (celle qui se termine le plus tard),
    /// <c>null</c> s'il n'y en a aucune.
    /// </summary>
    Task<SouscriptionAgence?> FindSouscriptionActiveAsync(int agenceId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>Annonces publiées par les membres de l'agence et agents rattachés, comptés par la base.</summary>
    Task<CapacitesAgence> GetCapacitesAsync(int agenceId, CancellationToken cancellationToken);
}
