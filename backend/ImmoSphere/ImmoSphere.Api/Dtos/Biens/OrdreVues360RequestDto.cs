using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Biens;

public sealed class OrdreVues360RequestDto
{
    [Required]
    public IReadOnlyList<int> VueIds { get; set; } = [];
}
