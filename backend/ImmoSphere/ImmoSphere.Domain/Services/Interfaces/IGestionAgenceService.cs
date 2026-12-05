using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>
/// Profil de l'agence de l'agent gestionnaire connecté (UC26, US 26.1).
/// L'agence se déduit toujours de l'utilisateur, jamais d'un identifiant envoyé par le client.
/// </summary>
public interface IGestionAgenceService
{
    Task<ProfilGestionAgence> GetProfilAsync(string identityUserId, CancellationToken cancellationToken);

    Task<ProfilGestionAgence> UpdateProfilAsync(
        string identityUserId,
        ModificationProfilAgence modification,
        CancellationToken cancellationToken);

    /// <summary>Remplace le logo par une image PNG, JPEG ou WebP.</summary>
    Task<ProfilGestionAgence> ReplaceLogoAsync(
        string identityUserId,
        ReadOnlyMemory<byte> contenu,
        string contentType,
        CancellationToken cancellationToken);

    Task<ProfilGestionAgence> DeleteLogoAsync(string identityUserId, CancellationToken cancellationToken);
}
