using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Biens;

public sealed class DepotPebRequestDto
{
    [Required]
    public IFormFile Fichier { get; set; } = null!;
}
