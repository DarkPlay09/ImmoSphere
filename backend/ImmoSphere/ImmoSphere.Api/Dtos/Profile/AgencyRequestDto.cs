using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Profile;

public sealed class AgencyRequestDto
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = "";

    [Required, MaxLength(20)]
    public string Bce { get; set; } = "";

    [Required, MaxLength(150)]
    public string Street { get; set; } = "";

    [Required, MaxLength(20)]
    public string Number { get; set; } = "";

    [Required, RegularExpression(@"[1-9][0-9]{3}")]
    public string PostalCode { get; set; } = "";

    [Required, MaxLength(150)]
    public string City { get; set; } = "";

    [Required, EmailAddress, MaxLength(254), RegularExpression(@"[^\s@]+@[^\s@]+\.[^\s@]+")]
    public string Email { get; set; } = "";

    [Required, MaxLength(30), RegularExpression(@"\+?[0-9](?:[ .()/\-]*[0-9]){7,14}")]
    public string Phone { get; set; } = "";

    public bool Accepted { get; set; }
    public List<IFormFile> Proofs { get; set; } = [];
}
