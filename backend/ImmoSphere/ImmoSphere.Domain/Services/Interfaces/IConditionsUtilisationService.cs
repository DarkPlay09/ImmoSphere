using ImmoSphere.Domain.Core.ConditionsUtilisation;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Conditions d'utilisation : consultation publique et gestion par l'administrateur (UC 36).</summary>
public interface IConditionsUtilisationService
{
    Task<ConditionsUtilisationPubliees?> GetPublieesAsync(string? langue, CancellationToken cancellationToken = default);

    Task<EtatConditionsUtilisation> GetEtatAsync(string currentIdentityUserId, CancellationToken cancellationToken = default);

    Task<VersionConditionsUtilisation> EnregistrerBrouillonAsync(
        string currentIdentityUserId,
        IReadOnlyDictionary<string, string?>? contenus,
        CancellationToken cancellationToken = default);

    Task<VersionConditionsUtilisation> PublierAsync(string currentIdentityUserId, CancellationToken cancellationToken = default);
}
