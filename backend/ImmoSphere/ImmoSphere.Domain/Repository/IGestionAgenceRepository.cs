using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Repository;

/// <summary>Accès au profil de l'agence de l'agent gestionnaire (UC26).</summary>
public interface IGestionAgenceRepository
{
    /// <summary>Rôle et agence de l'utilisateur ; <c>null</c> s'il n'a pas de profil applicatif.</summary>
    Task<GestionnaireAgence?> FindGestionnaireAsync(string identityUserId, CancellationToken cancellationToken);

    Task<ProfilGestionAgence?> GetProfilAsync(int agenceId, CancellationToken cancellationToken);

    /// <summary>Met à jour les seuls champs modifiables ; <c>false</c> si l'agence n'existe plus.</summary>
    Task<bool> UpdateProfilAsync(int agenceId, ModificationProfilAgence modification, CancellationToken cancellationToken);

    /// <summary>Remplace le chemin du logo (<c>null</c> pour le retirer) et renvoie l'ancien chemin.</summary>
    Task<string?> ReplaceLogoAsync(int agenceId, string? chemin, CancellationToken cancellationToken);
}
