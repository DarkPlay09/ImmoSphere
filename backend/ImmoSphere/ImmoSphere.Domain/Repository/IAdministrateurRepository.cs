using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Repository;

/// <summary>Persistance et requêtes de gestion des administrateurs de la plateforme (UC35).</summary>
public interface IAdministrateurRepository
{
    Task<PageAdministrateurs> ListAsync(
        RechercheAdministrateurs recherche,
        string currentIdentityUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CandidatAdministrateur>> SearchCandidatsAsync(
        string texte,
        int limite,
        CancellationToken cancellationToken);

    Task<(ResultatAttributionAdmin Resultat, AdministrateurCompte? Compte)> AttribuerDroitsAsync(
        int utilisateurId,
        DateTimeOffset dateAttribution,
        CancellationToken cancellationToken);

    Task<(ResultatRetraitAdmin Resultat, AdministrateurCompte? Compte)> RetirerDroitsAsync(
        int utilisateurId,
        CancellationToken cancellationToken);
}
