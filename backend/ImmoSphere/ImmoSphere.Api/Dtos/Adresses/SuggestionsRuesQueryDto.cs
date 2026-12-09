using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Adresses;

public sealed class SuggestionsRuesQueryDto
{
    [Required]
    [RegularExpression(@"^[0-9]{4}$")]
    public string CodePostal { get; init; } = string.Empty;

    [Required]
    [MinLength(2)]
    public string Rue { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^(fr|nl|de)$")]
    public string Langue { get; init; } = "fr";
}
