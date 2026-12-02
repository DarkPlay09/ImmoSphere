using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.RendezVous;

public sealed class AnnulationRendezVousRequestDto
{
    [StringLength(500)]
    public string? Motif { get; set; }
}