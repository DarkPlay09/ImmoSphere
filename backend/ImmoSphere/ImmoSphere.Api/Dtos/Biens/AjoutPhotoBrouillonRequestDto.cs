using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Biens;

public sealed class AjoutPhotoBrouillonRequestDto
{
    [Required]
    public IFormFile Fichier { get; set; } = null!;

    [MaxLength(300)]
    public string TexteAlternatif { get; set; } = string.Empty;
}
