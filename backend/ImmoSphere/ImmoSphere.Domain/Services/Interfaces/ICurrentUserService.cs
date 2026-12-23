namespace ImmoSphere.Domain.Services.Interfaces;

public record CurrentUser(
    string Id,
    string Email,
    string? GivenName,
    string? Name,
    string? PhoneNumber,
    string? Role,
    bool IsVerified,
    string Language,
    string? PhotoUrl,
    bool HasAgency,
    string? EnterpriseNumber,
    string? ApprovalNumber);

public interface ICurrentUserService
{
    Task<CurrentUser?> GetAsync(string userId, CancellationToken cancellationToken);
}
