using ImmoSphere.Domain.Core.Profil;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>Changement de mot de passe via Identity, qui vérifie le mot de passe actuel et ses propres règles.</summary>
public sealed class MotDePasseRepository : IMotDePasseRepository
{
    /// <summary>Code d'erreur d'Identity quand le mot de passe actuel ne correspond pas.</summary>
    private const string CodeMotDePasseIncorrect = nameof(IdentityErrorDescriber.PasswordMismatch);

    private readonly UserManager<ApplicationUser> _userManager;

    public MotDePasseRepository(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<ResultatChangementMotDePasse> ChangerAsync(string identityUserId, string actuel, string nouveau)
    {
        var user = await _userManager.FindByIdAsync(identityUserId);
        if (user is null)
        {
            return ResultatChangementMotDePasse.UtilisateurIntrouvable;
        }

        var resultat = await _userManager.ChangePasswordAsync(user, actuel, nouveau);
        if (resultat.Succeeded)
        {
            return ResultatChangementMotDePasse.Succes;
        }

        return resultat.Errors.Any(e => e.Code == CodeMotDePasseIncorrect)
            ? ResultatChangementMotDePasse.MotDePasseActuelIncorrect
            : ResultatChangementMotDePasse.NouveauMotDePasseRefuse;
    }
}
