namespace ImmoSphere.Domain.Services.Interfaces;

public interface IUpdateProfileService
{
    public Task<(string Id, string GivenName, string Name,
        string Email, string? PhoneNumber)> UpdateProfileAsync(string userId, string givenName, string name,
        string email, string? phoneNumber);
}