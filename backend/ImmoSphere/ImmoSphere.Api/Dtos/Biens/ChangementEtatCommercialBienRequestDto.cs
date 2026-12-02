using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Biens;

public sealed class ChangementEtatCommercialBienRequestDto
{
    [Required]
    [StringLength(50)]
    public string NouvelEtat { get; set; } = string.Empty;

    public DateOnly? DateFinOption { get; set; }
}