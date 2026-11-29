using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.RendezVous;

public sealed class CreationRendezVousRequestDto
{
    [Range(1, int.MaxValue)]
    public int BienId { get; set; }

    [Range(1, int.MaxValue)]
    public int DisponibiliteId { get; set; }
}