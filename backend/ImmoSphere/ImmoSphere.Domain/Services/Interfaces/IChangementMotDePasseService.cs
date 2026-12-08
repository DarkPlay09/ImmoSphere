using ImmoSphere.Domain.Core.Profil;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Changement du mot de passe depuis la page de profil (UC26, US 26.10).</summary>
public interface IChangementMotDePasseService
{
    Task<ResultatChangementMotDePasse> ChangerAsync(string identityUserId, string? actuel, string? nouveau);
}
