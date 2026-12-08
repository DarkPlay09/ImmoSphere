using ImmoSphere.Domain.Core.Profil;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Vérifie les règles du nouveau mot de passe avant de le confier au compte : un mot de passe actuel vide est
/// toujours incorrect, et un nouveau mot de passe non conforme n'atteint jamais la base.
/// </summary>
public sealed class ChangementMotDePasseService : IChangementMotDePasseService
{
    private readonly IMotDePasseRepository _repository;

    public ChangementMotDePasseService(IMotDePasseRepository repository)
    {
        _repository = repository;
    }

    public Task<ResultatChangementMotDePasse> ChangerAsync(string identityUserId, string? actuel, string? nouveau)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);

        if (string.IsNullOrEmpty(actuel))
        {
            return Task.FromResult(ResultatChangementMotDePasse.MotDePasseActuelIncorrect);
        }

        if (!ReglesMotDePasse.EstConforme(nouveau))
        {
            return Task.FromResult(ResultatChangementMotDePasse.NouveauMotDePasseRefuse);
        }

        return _repository.ChangerAsync(identityUserId, actuel, nouveau!);
    }
}
