namespace ImmoSphere.Api.Dtos.Faq;

public class UpdateProfileRequestDto
{
    public string GivenName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? EnterpriseNumber { get; set; }
    public string? ApprovalNumber { get; set; }
    public string? EmailChangeCode { get; set; }
}

public record RequestEmailChangeDto(string Email);
