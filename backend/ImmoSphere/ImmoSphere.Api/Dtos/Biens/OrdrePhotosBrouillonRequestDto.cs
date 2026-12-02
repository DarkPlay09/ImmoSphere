using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Biens;

public sealed class OrdrePhotosBrouillonRequestDto
{
    [Required]
    public IReadOnlyList<int> PhotoIds { get; set; } = [];
}
