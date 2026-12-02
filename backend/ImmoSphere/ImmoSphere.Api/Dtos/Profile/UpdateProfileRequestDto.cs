namespace ImmoSphere.Api.Dtos.Faq;

public class UpdateProfileRequestDto
{
    public string GivenName { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public string? PhoneNumber { get; set; }
}