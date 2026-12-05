using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Api.Dtos.Notaries;

public class NotaryProfileRequestDto
{
    public int ProvinceId { get; set; }
    public string Street { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
    public string? Box { get; set; }
    public string PostalCode { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<string> Languages { get; set; } = [];

    public NotaryProfile ToDomain() => new(ProvinceId, Street, Number, Box,
        PostalCode, City, Description, Languages);
}
