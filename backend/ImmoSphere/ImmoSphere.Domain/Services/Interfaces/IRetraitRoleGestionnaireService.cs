using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Résultat du retrait du rôle de gestionnaire (incluant l'identifiant d'agence pour la trace).</summary>
public sealed record ResultatRetraitRoleGestionnaire(int AgenceId, MembreEquipeAgence Membre);

/// <summary>Retrait du rôle de gestionnaire d'un autre gestionnaire de la même agence (N4 / D1).</summary>
public interface IRetraitRoleGestionnaireService
{
    Task<ResultatRetraitRoleGestionnaire> RetirerRoleAsync(
        string identityUserId,
        int agentId,
        CancellationToken cancellationToken);
}
