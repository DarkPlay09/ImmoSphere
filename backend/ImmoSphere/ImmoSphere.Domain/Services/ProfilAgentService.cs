using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Profil de l'agent connecté (UC26, US 26.10). Contrairement aux autres pages de l'espace, le rôle de
/// gestionnaire n'est pas exigé : il suffit d'être rattaché à une agence.
/// </summary>
public sealed class ProfilAgentService : IProfilAgentService
{
    /// <summary>Précision de la note moyenne affichée (une décimale, comme « 4,9 / 5 »).</summary>
    private const int DecimalesNote = 1;

    private readonly IProfilAgentRepository _repository;
    private readonly TimeProvider _timeProvider;

    public ProfilAgentService(IProfilAgentRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<ProfilAgent> GetProfilAsync(string identityUserId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);

        var mois = PeriodeMois.Contenant(_timeProvider.GetUtcNow());
        var profil = await _repository.GetProfilAsync(identityUserId, mois, cancellationToken)
                     ?? throw new AgenceNonRattacheeException();

        var statistiques = profil.Statistiques;
        return profil with
        {
            Statistiques = statistiques with
            {
                NoteMoyenne = statistiques.NoteMoyenne is double note
                    ? Math.Round(note, DecimalesNote, MidpointRounding.AwayFromZero)
                    : null,
            },
        };
    }
}
