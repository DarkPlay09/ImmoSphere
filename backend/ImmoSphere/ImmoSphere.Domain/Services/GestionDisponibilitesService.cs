using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public sealed class GestionDisponibilitesService(
    IGestionDisponibilitesRepository repository,
    TimeProvider timeProvider)
    : IGestionDisponibilitesService
{
    public const int NombreMaximumJoursCalendrier = 42;

    public Task<ResultatGestionDisponibilite> ConsulterAsync(
        string identityUserId,
        int bienId,
        DateOnly dateDebut,
        DateOnly dateFin,
        CancellationToken cancellationToken = default)
    {
        VerifierAcces(identityUserId, bienId);

        if (dateFin < dateDebut
            || dateFin.DayNumber - dateDebut.DayNumber
                >= NombreMaximumJoursCalendrier)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dateFin));
        }

        return repository.ConsulterAsync(
            identityUserId,
            bienId,
            dateDebut,
            dateFin,
            cancellationToken);
    }

    public Task<ResultatGestionDisponibilite> AjouterAsync(
        string identityUserId,
        int bienId,
        DateOnly date,
        TimeOnly heureDebut,
        TimeOnly heureFin,
        CancellationToken cancellationToken = default)
    {
        VerifierAcces(identityUserId, bienId);

        var validation =
            ReglesGestionDisponibilites.VerifierPlageHoraire(
                date,
                heureDebut,
                heureFin,
                timeProvider.GetUtcNow());

        if (validation.Statut
            != StatutGestionDisponibilite.Autorise)
        {
            return Task.FromResult(
                new ResultatGestionDisponibilite(
                    validation.Statut));
        }

        return repository.AjouterAsync(
            identityUserId,
            bienId,
            date,
            heureDebut,
            heureFin,
            cancellationToken);
    }
    
    public Task<ResultatGestionDisponibilite> ModifierAsync(
        string identityUserId,
        int bienId,
        int creneauId,
        DateOnly date,
        TimeOnly heureDebut,
        TimeOnly heureFin,
        CancellationToken cancellationToken = default)
    {
        VerifierAcces(identityUserId, bienId);

        if (creneauId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(creneauId));
        }

        var validation =
            ReglesGestionDisponibilites.VerifierPlageHoraire(
                date,
                heureDebut,
                heureFin,
                timeProvider.GetUtcNow());

        if (validation.Statut
            != StatutGestionDisponibilite.Autorise)
        {
            return Task.FromResult(
                new ResultatGestionDisponibilite(
                    validation.Statut));
        }

        return repository.ModifierAsync(
            identityUserId,
            bienId,
            creneauId,
            date,
            heureDebut,
            heureFin,
            cancellationToken);
    }
    
    public Task<ResultatGestionDisponibilite> SupprimerAsync(
        string identityUserId,
        int bienId,
        int creneauId,
        CancellationToken cancellationToken = default)
    {
        VerifierAcces(identityUserId, bienId);

        if (creneauId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(creneauId));
        }

        return repository.SupprimerAsync(
            identityUserId,
            bienId,
            creneauId,
            cancellationToken);
    }

    private static void VerifierAcces(
        string identityUserId,
        int bienId)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            throw new UnauthorizedAccessException();
        }

        if (bienId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(bienId));
        }
    }
}