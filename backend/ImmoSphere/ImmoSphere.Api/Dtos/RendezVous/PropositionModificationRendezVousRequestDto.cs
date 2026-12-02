using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.RendezVous;

public sealed class PropositionModificationRendezVousRequestDto
{
    [Range(1, int.MaxValue)]
    public int NouvelleDisponibiliteId { get; set; }
}