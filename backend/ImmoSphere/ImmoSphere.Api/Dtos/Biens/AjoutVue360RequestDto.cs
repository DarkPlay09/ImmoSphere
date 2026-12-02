using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Biens;

public sealed class AjoutVue360RequestDto
{
    [Required]
    public IFormFile Fichier { get; set; } = null!;
    [Required, MaxLength(100)]
    public string Libelle { get; set; } = string.Empty;
    [MaxLength(300)]
    public string TexteAlternatif { get; set; } = string.Empty;
}
