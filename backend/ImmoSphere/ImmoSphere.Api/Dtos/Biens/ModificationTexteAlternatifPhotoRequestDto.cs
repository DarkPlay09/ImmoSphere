using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Biens;

public sealed class ModificationTexteAlternatifPhotoRequestDto
{
    [Required]
    [MaxLength(300)]
    public string TexteAlternatif { get; set; } = string.Empty;
}
