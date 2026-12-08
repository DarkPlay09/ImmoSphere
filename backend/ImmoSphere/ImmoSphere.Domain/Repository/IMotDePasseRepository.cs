using ImmoSphere.Domain.Core.Profil;

namespace ImmoSphere.Domain.Repository;

/// <summary>Changement du mot de passe du compte connecté, en vérifiant le mot de passe actuel.</summary>
public interface IMotDePasseRepository
{
    Task<ResultatChangementMotDePasse> ChangerAsync(string identityUserId, string actuel, string nouveau);
}
