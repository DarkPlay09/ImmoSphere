using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Repository;

/// <summary>Accès aux données pour le signalement d'avis (US 9.3 et US 23.2).</summary>
public interface ISignalementAvisRepository
{
    /// <summary>Retrouve l'identifiant métier (<c>utilisateur.id_utilisateur</c>) d'un utilisateur Identity.</summary>
    Task<int?> FindUtilisateurIdAsync(string identityUserId, CancellationToken cancellationToken = default);

    /// <summary>Retrouve un avis noté visible publiquement ; <c>null</c> s'il n'existe pas ou n'est pas noté.</summary>
    Task<CibleSignalementAvis?> FindAvisPublicAsync(int avisId, CancellationToken cancellationToken = default);

    /// <summary>Indique si cet utilisateur a déjà signalé l'avis donné.</summary>
    Task<bool> ExisteAsync(int avisId, int auteurSignalementId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enregistre le signalement en base dans l'état « en attente de modération ».
    /// L'index unique sur (avis, auteur) gère les envois simultanés.
    /// </summary>
    /// <exception cref="Exceptions.AvisDejaSignaleException">Si l'auteur a déjà signalé cet avis.</exception>
    /// <exception cref="Exceptions.AvisSignalementIntrouvableException">Si l'avis a été supprimé entre-temps.</exception>
    Task<SignalementAvis> CreerAsync(
        int avisId,
        int auteurSignalementId,
        string motif,
        string? commentaire,
        DateTime dateSignalementUtc,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retourne, parmi <paramref name="avisIds"/>, ceux déjà signalés par l'utilisateur donné (une seule requête SQL).
    /// </summary>
    Task<IReadOnlySet<int>> GetAvisSignalesParUtilisateurAsync(
        int auteurSignalementId,
        IReadOnlyCollection<int> avisIds,
        CancellationToken cancellationToken = default);
}
