using ImmoSphere.Domain.Core.ConditionsUtilisation;

namespace ImmoSphere.Domain.Repository;

/// <summary>Accès aux versions des conditions d'utilisation (UC 36).</summary>
public interface IConditionsUtilisationRepository
{
    Task<EtatConditionsUtilisation> GetEtatAsync(CancellationToken cancellationToken = default);

    Task<ConditionsUtilisationPubliees?> GetPublieesAsync(string codeLangue, CancellationToken cancellationToken = default);

    /// <summary>Crée le brouillon s'il n'existe pas, sinon remplace ses textes.</summary>
    Task<VersionConditionsUtilisation> EnregistrerBrouillonAsync(
        int adminId,
        IReadOnlyDictionary<string, string> contenus,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default);

    /// <summary>Publie le brouillon de façon atomique : deux publications simultanées n'en produisent qu'une.</summary>
    Task<(ResultatPublicationConditions Resultat, VersionConditionsUtilisation? Version)> PublierBrouillonAsync(
        int adminId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default);
}
