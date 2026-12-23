namespace ImmoSphere.Domain.Repository;

public interface IUserRepository
{
    bool UserExists(string email);
    
    Task<string?> FindUnconfirmedUserIdAsync(string email);

    Task<string> CreateUserAsync(
        string name,
        string givenName,
        string email,
        string password,
        string accountType,
        string? bceNumber = null,
        string language = "fr"
    );

    Task<bool> CheckPassFor(string login, string password);
    
    Task<(string Prenom, string Nom)?> GetProfileNameAsync(
        string identityUserId,
        CancellationToken cancellationToken = default);

    Task<(string Email, string? PhoneNumber, string? Role, bool IsVerified)?> GetAccountInfoAsync(string userId);

    Task<(string? PhotoUrl, bool HasAgency, string Language)> GetUserNavigationContextAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<(string?, bool, string)>((null, false, "fr"));

    Task<(string? EnterpriseNumber, string? ApprovalNumber)> GetAgentProfessionalNumbersAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<(string?, string?)>((null, null));

    Task UpdateAgentProfessionalNumbersAsync(
        string identityUserId,
        string? phoneNumber,
        string? enterpriseNumber,
        string? approvalNumber,
        CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    Task<bool> IsEmailAvailableAsync(string userId, string email);

    Task<(string Id, string GivenName, string Name, string Email, string? PhoneNumber)>
        UpdateProfileAsync(
            string userId,
            string givenName,
            string name,
            string email,
            string? phoneNumber,
            string? emailChangeToken = null);
}