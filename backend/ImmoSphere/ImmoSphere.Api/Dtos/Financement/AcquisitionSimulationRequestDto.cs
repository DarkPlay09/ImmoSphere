using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Financement;

public sealed class AcquisitionSimulationRequestDto
{
    [Required]
    public decimal? PurchasePrice { get; init; }

    [Required]
    public string? Region { get; init; }

    [Required]
    public bool? EligibleForReducedRegime { get; init; }

    [Required]
    public DateOnly? ReferenceDate { get; init; }
}