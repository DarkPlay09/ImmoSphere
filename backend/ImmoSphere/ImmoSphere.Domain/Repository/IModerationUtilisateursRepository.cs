using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Repository;

/// <summary>Accès aux données pour la modération des utilisateurs (UC 32).</summary>
public interface IModerationUtilisateursRepository
{
    Task<PageUtilisateursAdmin> ListAsync(
        RechercheUtilisateursAdmin recherche,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default);

    Task<UtilisateurAdminDetail?> GetDetailAsync(
        int utilisateurId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default);

    Task<(CibleModerationUtilisateur? Cible, AvertissementUtilisateur? Avertissement)> AvertirAsync(
        int utilisateurId,
        int adminId,
        string message,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default);

    Task<(ResultatSuspensionUtilisateur Resultat, CibleModerationUtilisateur? Cible, SuspensionActive? Suspension)> SuspendreAsync(
        int utilisateurId,
        int adminId,
        TypeSuspension type,
        string motif,
        DateTimeOffset nowUtc,
        DateTimeOffset? dateFinUtc,
        CancellationToken cancellationToken = default);

    Task<(ResultatReactivationUtilisateur Resultat, CibleModerationUtilisateur? Cible)> ReactiverAsync(
        int utilisateurId,
        int adminId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default);
}
