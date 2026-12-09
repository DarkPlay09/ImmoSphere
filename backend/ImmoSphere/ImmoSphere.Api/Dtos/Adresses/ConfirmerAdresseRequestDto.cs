namespace ImmoSphere.Api.Dtos.Adresses;

using System.ComponentModel.DataAnnotations;

public sealed class ConfirmerAdresseRequestDto : IValidatableObject
{
    public string? Rue { get; init; }

    public string? IdentifiantRueBest { get; init; }

    [Required]
    public string Numero { get; init; } = string.Empty;

    [Required]
    [RegularExpression(@"^[0-9]{4}$")]
    public string CodePostal { get; init; } = string.Empty;

    public string? Boite { get; init; }

    [Required]
    [RegularExpression("^(fr|nl|de)$")]
    public string Langue { get; init; } = "fr";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Rue) && string.IsNullOrWhiteSpace(IdentifiantRueBest))
            yield return new ValidationResult("Saisissez un nom de rue ou sélectionnez une rue BeSt.",
                [nameof(Rue), nameof(IdentifiantRueBest)]);
    }
}
