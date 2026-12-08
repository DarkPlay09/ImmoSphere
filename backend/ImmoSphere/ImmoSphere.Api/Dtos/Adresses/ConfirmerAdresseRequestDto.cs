namespace ImmoSphere.Api.Dtos.Adresses;

using System.ComponentModel.DataAnnotations;

public sealed class ConfirmerAdresseRequestDto
{
    [Required]
    public string Rue { get; init; } = string.Empty;

    [Required]
    public string Numero { get; init; } = string.Empty;

    [Required]
    [RegularExpression(@"^[0-9]{4}$")]
    public string CodePostal { get; init; } = string.Empty;

    public string? Boite { get; init; }

    [Required]
    [RegularExpression("^(fr|nl|de)$")]
    public string Langue { get; init; } = "fr";
}