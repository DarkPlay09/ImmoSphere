using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>Règles métier de modération des avis signalés (UC 34, US 34.1 à 34.3).</summary>
public sealed class ModerationAvisService : IModerationAvisService
{
    private readonly IAdminAccesService _accesService;
    private readonly IModerationAvisRepository _repository;
    private readonly INotificationModerationService _notificationService;
    private readonly TimeProvider _timeProvider;

    public ModerationAvisService(
        IAdminAccesService accesService,
        IModerationAvisRepository repository,
        INotificationModerationService notificationService,
        TimeProvider timeProvider)
    {
        _accesService = accesService;
        _repository = repository;
        _notificationService = notificationService;
        _timeProvider = timeProvider;
    }

    public async Task<PageAvisSignales> ListAsync(
        string currentIdentityUserId,
        string? recherche,
        string? statut,
        int page,
        int taillePage,
        CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        ValidationModerationAdmin.ValiderPagination(page, taillePage);

        var criteres = new RechercheAvisSignales(
            ValidationModerationAdmin.NormaliserRecherche(recherche),
            ParserStatut(statut),
            page,
            taillePage);

        return await _repository.ListAsync(criteres, cancellationToken);
    }

    public async Task<AvisSignaleDetail> GetDetailAsync(
        string currentIdentityUserId,
        int avisId,
        CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        if (avisId <= 0)
        {
            throw new ModerationNotFoundException(RessourceModeration.Avis, "Avis introuvable.");
        }

        return await _repository.GetDetailAsync(avisId, cancellationToken)
            ?? throw new ModerationNotFoundException(RessourceModeration.Avis, "Avis introuvable.");
    }

    public async Task<ResultatSuppressionAvis> SupprimerAvisAsync(
        string currentIdentityUserId,
        int avisId,
        string? motif,
        CancellationToken cancellationToken = default)
    {
        var admin = await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        if (avisId <= 0)
        {
            throw new ModerationNotFoundException(RessourceModeration.Avis, "Avis introuvable.");
        }

        string motifValide = ValidationModerationAdmin.ValiderMotifObligatoire(
            motif,
            RegleModerationInvalide.MotifObligatoire);

        var sortie = await _repository.SupprimerAvisAsync(
            avisId,
            admin.Id,
            motifValide,
            _timeProvider.GetUtcNow(),
            cancellationToken);

        switch (sortie.Statut)
        {
            case ResultatSuppressionAvisStatut.AvisIntrouvable:
                throw new ModerationNotFoundException(RessourceModeration.Avis, "Avis introuvable.");
            case ResultatSuppressionAvisStatut.DejaSupprime:
                throw new ModerationConflitException(
                    ConflitModeration.AvisDejaSupprime,
                    "Cet avis a déjà été supprimé par la modération.",
                    sortie.Decision);
        }

        if (!string.IsNullOrWhiteSpace(sortie.EmailAuteur))
        {
            await _notificationService.NotifierSuppressionAvisAsync(
                sortie.EmailAuteur,
                sortie.PrenomAuteur ?? string.Empty,
                sortie.ProfilEvalueNom ?? string.Empty,
                motifValide);
        }

        return new ResultatSuppressionAvis(
            avisId,
            sortie.Decision!,
            sortie.NouvelleNoteMoyenne,
            sortie.NouveauNombreAvis);
    }

    private static StatutAvisModeration ParserStatut(string? raw) =>
        (raw ?? "a_examiner").Trim().ToLowerInvariant() switch
        {
            "" or "a_examiner" => StatutAvisModeration.AExaminer,
            "supprimes" => StatutAvisModeration.Supprime,
            _ => throw new ModerationValidationException(
                RegleModerationInvalide.FiltreInvalide,
                "Filtre de statut d'avis invalide."),
        };
}
