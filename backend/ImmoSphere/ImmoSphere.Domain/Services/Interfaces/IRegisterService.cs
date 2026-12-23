namespace ImmoSphere.Domain.Services.Interfaces;

public interface IRegisterService
{
    public Task CreateUserAsync(
        string name,
        string givenName,
        string email,
        string password,
        string accountType,
        bool conditions,
        string? bceNumber = null,
        string? phoneNumber = null,
        string? approvalNumber = null,
        string? language = null);

    public Task<string?> VerifyCodeAsync(string email, string code);

    Task ResendConfirmationCodeAsync(string email, string? language = null);
}
