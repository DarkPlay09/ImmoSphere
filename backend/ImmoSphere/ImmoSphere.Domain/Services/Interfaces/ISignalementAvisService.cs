using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>
/// Service partagé de signalement d'un avis (US 9.3 côté public et US 23.2 côté gestion d'agence).
/// L'avis signalé reste toujours visible tant qu'aucune modération (UC 34) n'a statué.
/// </summary>
public interface ISignalementAvisService
{
    /// <summary>Enregistre le signalement d'un avis public par un utilisateur connecté.</summary>
    /// <exception cref="Exceptions.SignalementAvisInvalideException">Si le motif est absent/inconnu ou le commentaire trop long.</exception>
    /// <exception cref="Exceptions.AvisSignalementIntrouvableException">Si l'avis n'existe pas ou n'est pas visible.</exception>
    /// <exception cref="Exceptions.SignalementPropreAvisException">Si l'utilisateur tente de signaler son propre avis.</exception>
    /// <exception cref="Exceptions.AvisDejaSignaleException">Si l'utilisateur a déjà signalé cet avis.</exception>
    Task<SignalementAvis> SignalerPublicAsync(
        string identityUserId,
        int avisId,
        string? motif,
        string? commentaire,
        CancellationToken cancellationToken = default);

    /// <summary>Enregistre le signalement d'un avis de son agence par un agent gestionnaire.</summary>
    /// <exception cref="Exceptions.AgenceManagerRequiredException">Si l'utilisateur n'est pas gestionnaire.</exception>
    /// <exception cref="Exceptions.AgenceNonRattacheeException">Si le gestionnaire n'a pas d'agence.</exception>
    /// <exception cref="Exceptions.SignalementAvisInvalideException">Si le motif est absent/inconnu ou le commentaire trop long.</exception>
    /// <exception cref="Exceptions.AvisSignalementIntrouvableException">Si l'avis n'existe pas ou appartient à une autre agence.</exception>
    /// <exception cref="Exceptions.AvisDejaSignaleException">Si ce gestionnaire a déjà signalé cet avis.</exception>
    Task<SignalementAvis> SignalerParAgenceAsync(
        string identityUserId,
        int avisId,
        string? motif,
        string? commentaire,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Parmi <paramref name="avisIds"/>, retourne les avis déjà signalés par l'utilisateur connecté
    /// (ensemble vide si anonyme ou liste vide). Ne révèle aucun autre signalement.
    /// </summary>
    Task<IReadOnlySet<int>> GetAvisSignalesParUtilisateurAsync(
        string? identityUserId,
        IReadOnlyCollection<int> avisIds,
        CancellationToken cancellationToken = default);
}
