namespace ImmoSphere.Api.Dtos.auth;

public class RegisterRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string GivenName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string AccountType { get; set; } = string.Empty;
    public string? BceNumber { get; set; }
    public string? PhoneNumber { get; set; }
    public string? ApprovalNumber { get; set; }
    public bool Conditions { get; set; }
}
