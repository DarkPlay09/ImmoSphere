using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public sealed class EtatCommercialBienService(IEtatCommercialBienRepository repository) : IEtatCommercialBienService
{
    public Task<ResultatChangementEtatBien> ConsulterAsync(string identityUserId, int bienId, CancellationToken cancellationToken = default)
    {
        VerifierParametres(identityUserId, bienId);
        
        return repository.ConsulterAsync(identityUserId, bienId, cancellationToken);
    }

    public Task<ResultatChangementEtatBien> ModifierAsync(string identityUserId, int bienId, string nouvelEtat,
        DateOnly? dateFinOption, CancellationToken cancellationToken = default)
    {
        VerifierParametres(identityUserId, bienId);

        if (!EtatsCommerciauxBien.EstValide(nouvelEtat))
        {
            return Task.FromResult(new ResultatChangementEtatBien(StatutChangementEtatBien.EtatInvalide));
        }
        
        return repository.ModifierAsync(
            identityUserId,
            bienId,
            nouvelEtat,
            dateFinOption,
            cancellationToken);
    }
    
    public Task<IReadOnlyList<MesBiensEtatCommercialResume>> ListerMesBiensAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            throw new UnauthorizedAccessException();
        }

        return repository.ListerMesBiensAsync(
            identityUserId,
            cancellationToken);
    }

    private static void VerifierParametres(string identityUserId, int bienId)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            throw new UnauthorizedAccessException();
        }

        if (bienId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bienId));
        }
    }
}