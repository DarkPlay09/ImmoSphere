using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Gestion et modération des utilisateurs par l'administrateur (UC 32, US 32.1 à 32.5).</summary>
public interface IModerationUtilisateursService
{
    Task<PageUtilisateursAdmin> ListAsync(
        string currentIdentityUserId,
        string? recherche,
        string? statut,
        string? signalements,
        string? typeCompte,
        string? tri,
        int page,
        int taillePage,
        CancellationToken cancellationToken = default);

    Task<UtilisateurAdminDetail> GetDetailAsync(
        string currentIdentityUserId,
        int utilisateurId,
        CancellationToken cancellationToken = default);

    Task<AvertissementUtilisateur> AvertirAsync(
        string currentIdentityUserId,
        int utilisateurId,
        string? message,
        CancellationToken cancellationToken = default);

    Task<SuspensionActive> SuspendreAsync(
        string currentIdentityUserId,
        int utilisateurId,
        string? type,
        int? dureeJours,
        string? motif,
        CancellationToken cancellationToken = default);

    Task ReactiverAsync(
        string currentIdentityUserId,
        int utilisateurId,
        CancellationToken cancellationToken = default);
}
