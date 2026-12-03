namespace ImmoSphere.Api.Dtos.Biens;

/// <summary>Vendeur d'un bien pour la carte « Agent du bien » : nom affiché, photo et agence (absente pour un particulier).</summary>
public sealed class VendeurBienResponseDto
{
    public string Nom { get; init; } = string.Empty;

    public string? PhotoProfil { get; init; }

    public int? AgenceId { get; init; }

    public string? NomAgence { get; init; }
}
