using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Publication et suppression, par l'acheteur, de son avis sur le vendeur d'une vente (UC13).</summary>
public interface IAvisVenteService
{
    Task<IReadOnlyList<AchatAvis>> GetMesAchatsAsync(string identityUserId, CancellationToken cancellationToken = default);

    /// <exception cref="Exceptions.AvisVenteInvalideException">Si la note ou le message ne respecte pas les règles.</exception>
    /// <exception cref="Exceptions.VenteNotFoundException">Si la vente n'existe pas ou n'appartient pas à l'utilisateur.</exception>
    /// <exception cref="Exceptions.AvisAlreadyExistsException">Si un avis existe déjà pour la vente.</exception>
    Task<AvisVente> PublierAsync(
        string identityUserId,
        int venteId,
        int? note,
        string? commentaire,
        CancellationToken cancellationToken = default);

    /// <exception cref="Exceptions.VenteNotFoundException">Si la vente n'existe pas ou n'appartient pas à l'utilisateur.</exception>
    /// <exception cref="Exceptions.AvisNotFoundException">Si aucun avis n'existe pour la vente.</exception>
    Task SupprimerAsync(string identityUserId, int venteId, CancellationToken cancellationToken = default);
}
