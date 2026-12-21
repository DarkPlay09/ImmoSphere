using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Biens;

public sealed class ModificationLibelleVue360RequestDto
{
    [Required, MaxLength(100)]
    public string Libelle { get; set; } = string.Empty;
}
