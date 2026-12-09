using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Adresses;

public sealed class ConfirmerAdresseParIdentifiantRequestDto
{
    [Required]
    public string IdentifiantBest { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^(fr|nl|de)$")]
    public string Langue { get; init; } = "fr";
}
