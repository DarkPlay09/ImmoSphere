using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.RendezVous;

public sealed class AjoutDisponibiliteRequestDto
{
    [Required]
    public DateOnly? Date { get; init; }

    [Required]
    public TimeOnly? HeureDebut { get; init; }

    [Required]
    public TimeOnly? HeureFin { get; init; }
}