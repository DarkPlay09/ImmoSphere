using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Repository;

/// <summary>Avis reçus par les agents d'une agence (seuls les avis notés sont pris en compte).</summary>
public interface IAvisRepository
{
    /// <summary>Moyenne et nombre d'avis par note, calculés en base.</summary>
    Task<StatistiquesAvis> GetStatistiquesByAgenceAsync(int agenceId, CancellationToken cancellationToken = default);

    /// <summary>Avis du plus récent au plus ancien (puis par identifiant décroissant), en sautant les <paramref name="offset"/> premiers.</summary>
    Task<IReadOnlyList<AvisAgence>> GetPageByAgenceAsync(
        int agenceId,
        int offset,
        int count,
        CancellationToken cancellationToken = default);
}
