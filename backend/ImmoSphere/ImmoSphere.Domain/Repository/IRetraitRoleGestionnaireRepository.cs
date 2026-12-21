namespace ImmoSphere.Domain.Repository;

/// <summary>Résultat de recherche d'un agent ciblé pour retrait du rôle de gestionnaire (N4 / D1).</summary>
public sealed record CibleRetraitRoleGestionnaire(
    int Id,
    int? AgenceId,
    string IdentityUserId,
    bool EstGestionnaire);

/// <summary>Persistance du retrait du rôle de gestionnaire sans retirer l'agent de l'agence (N4 / D1).</summary>
public interface IRetraitRoleGestionnaireRepository
{
    Task<CibleRetraitRoleGestionnaire?> FindCibleAsync(int agentId, CancellationToken cancellationToken);

    Task<int> CountGestionnairesAsync(int agenceId, CancellationToken cancellationToken);

    /// <summary>
    /// Retire le rôle « Agent gestionnaire » tout en conservant le rôle « Agent immobilier »
    /// et le rattachement à l'agence. Renvoie <c>false</c> si un conflit concurrent empêche le retrait.
    /// </summary>
    Task<bool> RetirerRoleGestionnaireAsync(int agentId, int agenceId, CancellationToken cancellationToken);
}
