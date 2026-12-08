using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Page « Mon profil » de l'espace agence (UC26, US 26.10), ouverte à tout agent d'une agence.</summary>
public interface IProfilAgentService
{
    /// <summary>Profil de l'agent connecté ; refuse un utilisateur sans agence.</summary>
    Task<ProfilAgent> GetProfilAsync(string identityUserId, CancellationToken cancellationToken);
}
