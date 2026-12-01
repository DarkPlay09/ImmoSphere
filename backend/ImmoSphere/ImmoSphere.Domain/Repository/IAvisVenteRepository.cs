using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Repository;

/// <summary>Ventes d'un acheteur et avis qu'il publie sur leur vendeur (UC13).</summary>
public interface IAvisVenteRepository
{
    /// <summary>Achats de l'utilisateur, de la vente la plus récente à la plus ancienne, avec leur avis.</summary>
    Task<IReadOnlyList<AchatAvis>> GetAchatsAsync(string identityUserId, CancellationToken cancellationToken = default);

    /// <summary>La vente, seulement si l'utilisateur en est l'acheteur ; <c>null</c> sinon.</summary>
    Task<VenteAchetee?> FindVenteAcheteeAsync(
        string identityUserId,
        int venteId,
        CancellationToken cancellationToken = default);

    /// <exception cref="Exceptions.AvisAlreadyExistsException">Si un avis existe déjà pour la vente.</exception>
    Task<AvisVente> AddAsync(NouvelAvisVente avis, CancellationToken cancellationToken = default);

    /// <exception cref="Exceptions.AvisNotFoundException">Si l'avis n'existe plus.</exception>
    Task DeleteAsync(int venteId, int avisId, CancellationToken cancellationToken = default);
}
