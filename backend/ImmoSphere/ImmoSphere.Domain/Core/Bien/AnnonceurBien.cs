namespace ImmoSphere.Domain.Core.Bien;

/// <summary>
/// Informations publiques du vendeur d'un bien (l'utilisateur qui l'a publié), affichées dans la carte « Agent du bien ».
/// Jamais d'e-mail de connexion ni d'identifiant d'utilisateur.
/// </summary>
public class AnnonceurBien
{
    /// <summary>« Prénom + initiale du nom » (« Noah L. »).</summary>
    public string NomAffiche { get; init; } = string.Empty;

    /// <summary>Chemin de la photo de profil, servi par l'API ; <c>null</c> sans photo.</summary>
    public string? PhotoProfil { get; init; }

    /// <summary>Agence du vendeur ; <c>null</c> pour un particulier.</summary>
    public int? AgenceId { get; init; }

    public string? NomAgence { get; init; }
}
