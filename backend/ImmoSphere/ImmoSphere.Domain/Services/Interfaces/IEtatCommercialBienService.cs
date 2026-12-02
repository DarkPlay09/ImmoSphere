using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface IEtatCommercialBienService
{
    Task<ResultatChangementEtatBien> ConsulterAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken = default);
    
    Task<ResultatChangementEtatBien> ModifierAsync(
        string identityUserId,
        int bienId,
        string nouvelEtat,
        DateOnly? dateFinOption,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<MesBiensEtatCommercialResume>> ListerMesBiensAsync(
        string identityUserId,
        CancellationToken cancellationToken = default);
}