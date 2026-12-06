using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Biens;

public sealed class LancerRetouchePhotoIaRequest : IValidatableObject
{
    [StringLength(20)]
    public string? Mode { get; init; }

    [StringLength(400)]
    public string? Prompt { get; init; }

    [StringLength(30)]
    public string? Action { get; init; }

    [StringLength(30)]
    public string? TypePiece { get; init; }

    [StringLength(30)]
    public string? Style { get; init; }

    [StringLength(120)]
    public string? Cible { get; init; }

    [StringLength(160)]
    public string? Remplacement { get; init; }

    [StringLength(80)]
    public string? Couleur { get; init; }

    [StringLength(400)]
    public string? InstructionsSupplementaires { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        ConstructeurPromptRetoucheIa.Valider(this);
}
