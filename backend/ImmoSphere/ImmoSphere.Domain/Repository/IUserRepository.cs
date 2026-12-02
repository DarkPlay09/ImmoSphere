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
        string accountType
    );

    Task<bool> CheckPassFor(string login, string password);
    
    Task<(string Prenom, string Nom)?> GetProfileNameAsync(
        string identityUserId,
        CancellationToken cancellationToken = default);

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