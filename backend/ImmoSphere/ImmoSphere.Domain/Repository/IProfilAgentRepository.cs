using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Repository;

/// <summary>Lecture du profil de l'agent connecté pour la page « Mon profil » de l'espace agence (UC26).</summary>
public interface IProfilAgentRepository
{
    /// <summary>
    /// Profil de l'utilisateur et ses chiffres sur <paramref name="mois"/> ; <c>null</c> s'il n'a pas de profil
    /// applicatif. <see cref="ProfilAgent.Agence"/> n'est jamais nul : un utilisateur sans agence renvoie <c>null</c>.
    /// </summary>
    Task<ProfilAgent?> GetProfilAsync(string identityUserId, PeriodeMois mois, CancellationToken cancellationToken);
}
