using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface IGestionDisponibilitesService
{
    Task<ResultatGestionDisponibilite> ConsulterAsync(
        string identityUserId,
        int bienId,
        DateOnly dateDebut,
        DateOnly dateFin,
        CancellationToken cancellationToken = default);

    Task<ResultatGestionDisponibilite> AjouterAsync(
        string identityUserId,
        int bienId,
        DateOnly date,
        TimeOnly heureDebut,
        TimeOnly heureFin,
        CancellationToken cancellationToken = default);
}