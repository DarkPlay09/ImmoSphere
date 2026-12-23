using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services.Auth;

public class CurrentUserService(IUserRepository users) : ICurrentUserService
{
    public async Task<CurrentUser?> GetAsync(string userId, CancellationToken cancellationToken)
    {
        var account = await users.GetAccountInfoAsync(userId);
        if (account == null) return null;

        var profile = await users.GetProfileNameAsync(userId, cancellationToken);
        var navigation = await users.GetUserNavigationContextAsync(userId, cancellationToken);
        var numbers = await users.GetAgentProfessionalNumbersAsync(userId, cancellationToken);

        return new CurrentUser(
            userId, account.Value.Email, profile?.Prenom, profile?.Nom,
            account.Value.PhoneNumber, account.Value.Role, account.Value.IsVerified,
            navigation.Language, navigation.PhotoUrl, navigation.HasAgency,
            numbers.EnterpriseNumber, numbers.ApprovalNumber);
    }
}
