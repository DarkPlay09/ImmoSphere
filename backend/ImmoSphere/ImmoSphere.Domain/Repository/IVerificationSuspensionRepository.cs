using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Repository;

/// <summary>Accès rapide en lecture seule à l'état de suspension active d'un compte (connexion et middleware API).</summary>
public interface IVerificationSuspensionRepository
{
    Task<SuspensionActive?> GetActiveByEmailAsync(
        string email,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default);

    Task<SuspensionActive?> GetActiveByIdentityUserIdAsync(
        string identityUserId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default);
}
