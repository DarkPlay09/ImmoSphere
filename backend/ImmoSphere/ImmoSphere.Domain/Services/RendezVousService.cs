using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Repositories;

namespace ImmoSphere.Domain.Services;

public class RendezVousService : IRendezVousService
{
    private readonly IDisponibiliteRepository
        _disponibiliteRepository;

    private readonly IRendezVousRepository
        _rendezVousRepository;

    private readonly TimeProvider _timeProvider;

    public RendezVousService(
        IDisponibiliteRepository disponibiliteRepository,
        IRendezVousRepository rendezVousRepository,
        TimeProvider timeProvider)
    {
        _disponibiliteRepository = disponibiliteRepository;
        _rendezVousRepository = rendezVousRepository;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<CreneauVisite>>
        GetDisponibilitesAsync(
            int bienId,
            CancellationToken cancellationToken = default)
    {
        ValidateId(bienId, nameof(bienId));

        var isPublished = await _disponibiliteRepository
            .IsPublishedBienAsync(
                bienId,
                cancellationToken);

        if (!isPublished)
        {
            throw new KeyNotFoundException(
                "Le bien demandé est introuvable ou indisponible.");
        }

        return await _disponibiliteRepository
            .GetDisponibilitesLibresAsync(
                bienId,
                _timeProvider.GetUtcNow(),
                cancellationToken);
    }

    public Task<ResultatCreationRendezVous> CreateAsync(
        string identityUserId,
        int bienId,
        int disponibiliteId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentity(identityUserId);

        ValidateId(bienId, nameof(bienId));
        ValidateId(disponibiliteId, nameof(disponibiliteId));

        return _rendezVousRepository.CreateAsync(
            identityUserId,
            bienId,
            disponibiliteId,
            cancellationToken);
    }

    public async Task<IReadOnlyList<RendezVousResume>>
        GetMesDemandesAsync(
            string identityUserId,
            CancellationToken cancellationToken = default)
    {
        var utilisateurId = await GetUtilisateurIdAsync(
            identityUserId,
            cancellationToken);

        return await _rendezVousRepository.GetMesDemandesAsync(
            utilisateurId,
            cancellationToken);
    }

    public async Task<IReadOnlyList<RendezVousResume>>
        GetDemandesRecuesAsync(
            string identityUserId,
            CancellationToken cancellationToken = default)
    {
        var utilisateurId = await GetUtilisateurIdAsync(
            identityUserId,
            cancellationToken);

        return await _rendezVousRepository.GetDemandesRecuesAsync(
            utilisateurId,
            cancellationToken);
    }

    public Task<StatutTraitementRendezVous> AccepterAsync(
        string identityUserId,
        int rendezVousId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentity(identityUserId);
        ValidateId(rendezVousId, nameof(rendezVousId));

        return _rendezVousRepository.TraiterAsync(
            identityUserId,
            rendezVousId,
            true,
            cancellationToken);
    }

    public Task<StatutTraitementRendezVous> RefuserAsync(
        string identityUserId,
        int rendezVousId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentity(identityUserId);
        ValidateId(rendezVousId, nameof(rendezVousId));

        return _rendezVousRepository.TraiterAsync(
            identityUserId,
            rendezVousId,
            false,
            cancellationToken);
    }
    
    public Task<ResultatPropositionModification> ProposerModificationAsync(
        string identityUserId,
        int rendezVousId,
        int nouvelleDisponibiliteId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentity(identityUserId);

        ValidateId(rendezVousId, nameof(rendezVousId));
        ValidateId(
            nouvelleDisponibiliteId,
            nameof(nouvelleDisponibiliteId));

        return _rendezVousRepository.ProposerModificationAsync(
            identityUserId,
            rendezVousId,
            nouvelleDisponibiliteId,
            cancellationToken);
    }

    private async Task<int> GetUtilisateurIdAsync(
        string identityUserId,
        CancellationToken cancellationToken)
    {
        ValidateIdentity(identityUserId);

        var utilisateurId =
            await _rendezVousRepository.FindUtilisateurIdAsync(
                identityUserId,
                cancellationToken);

        if (utilisateurId is null)
        {
            throw new UnauthorizedAccessException(
                "Aucun profil utilisateur associé à ce compte.");
        }

        return utilisateurId.Value;
    }
    
    public Task<ConsultationModificationsRendezVous> ConsulterModificationsAsync(
        string identityUserId,
        int rendezVousId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentity(identityUserId);
        ValidateId(rendezVousId, nameof(rendezVousId));

        return _rendezVousRepository.ConsulterModificationsAsync(
            identityUserId,
            rendezVousId,
            cancellationToken);
    }

    public Task<StatutTraitementModification> TraiterModificationAsync(
        string identityUserId,
        int rendezVousId,
        int modificationId,
        bool accepter,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentity(identityUserId);

        ValidateId(rendezVousId, nameof(rendezVousId));
        ValidateId(modificationId, nameof(modificationId));

        return _rendezVousRepository.TraiterModificationAsync(
            identityUserId,
            rendezVousId,
            modificationId,
            accepter,
            cancellationToken);
    }
    
    public Task<StatutAnnulationRendezVous> AnnulerAsync(
        string identityUserId,
        int rendezVousId,
        string? motif,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentity(identityUserId);
        ValidateId(rendezVousId, nameof(rendezVousId));

        motif = string.IsNullOrWhiteSpace(motif)
            ? null
            : motif.Trim();

        if (motif is not null && motif.Length > 500)
        {
            return Task.FromResult(
                StatutAnnulationRendezVous.MotifInvalide);
        }

        return _rendezVousRepository.AnnulerAsync(
            identityUserId,
            rendezVousId,
            motif,
            cancellationToken);
    }

    private static void ValidateIdentity(
        string identityUserId)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            throw new UnauthorizedAccessException(
                "L'utilisateur doit être authentifié.");
        }
    }

    private static void ValidateId(
        int id,
        string parameterName)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                "L'identifiant doit être positif.");
        }
    }
}