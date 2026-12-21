namespace ImmoSphere.Domain.Services.Interfaces;

public interface IUpdateProfileService
{
    public Task<(string Id, string GivenName, string Name,
        string Email, string? PhoneNumber)> UpdateProfileAsync(string userId, string givenName, string name,
        string email, string? phoneNumber);

    public async Task<(string Id, string GivenName, string Name,
        string Email, string? PhoneNumber, string? EnterpriseNumber, string? ApprovalNumber)>
        UpdateProfileWithProfessionalFieldsAsync(
            string userId,
            string givenName,
            string name,
            string email,
            string? phoneNumber,
            string? enterpriseNumber,
            string? approvalNumber,
            string? emailChangeToken = null)
    {
        var updated = await UpdateProfileAsync(userId, givenName, name, email, phoneNumber);
        return (updated.Id, updated.GivenName, updated.Name, updated.Email, updated.PhoneNumber, enterpriseNumber, approvalNumber);
    }
}
