using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Biens;

public sealed class CreationBrouillonBienRequestDto
{
    [Range(1, int.MaxValue)]
    public int TypeBienId { get; set; }

    [Range(1, int.MaxValue)]
    public int TypeTransactionId { get; set; }
}
