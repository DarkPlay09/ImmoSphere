using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Repository;

/// <summary>Avis reçus par les agents d'une agence ou par un utilisateur (seuls les avis notés sont pris en compte).</summary>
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

    /// <summary>Moyenne et nombre d'avis par note reçus par l'utilisateur, calculés en base.</summary>
    Task<StatistiquesAvis> GetStatistiquesByUtilisateurAsync(int utilisateurId, CancellationToken cancellationToken = default);

    /// <summary>Avis reçus par l'utilisateur, dans le même ordre que <see cref="GetPageByAgenceAsync"/>.</summary>
    Task<IReadOnlyList<AvisAgence>> GetPageByUtilisateurAsync(
        int utilisateurId,
        int offset,
        int count,
        CancellationToken cancellationToken = default);

    /// <summary>Vendeur d'un bien publié ; <c>null</c> si le bien n'existe pas ou n'est pas publié.</summary>
    Task<VendeurBien?> FindVendeurDuBienPublieAsync(int bienId, CancellationToken cancellationToken = default);
}
