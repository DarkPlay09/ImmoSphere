using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Gestion des administrateurs de la plateforme (UC35, US 35.1 à 35.3).</summary>
public interface IAdministrateurService
{
    Task<PageAdministrateurs> ListAsync(
        string identityUserId,
        string? recherche,
        int page,
        int taillePage,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CandidatAdministrateur>> SearchCandidatsAsync(
        string identityUserId,
        string? recherche,
        int limite,
        CancellationToken cancellationToken);

    Task<AdministrateurCompte> AttribuerDroitsAsync(
        string identityUserId,
        int utilisateurId,
        CancellationToken cancellationToken);

    Task RetirerDroitsAsync(
        string identityUserId,
        int utilisateurId,
        CancellationToken cancellationToken);
}
