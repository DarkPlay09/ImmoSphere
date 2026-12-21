using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>Règles métier de modération des annonces signalées (UC 33, US 33.1 à 33.3).</summary>
public sealed class ModerationAnnoncesService : IModerationAnnoncesService
{
    private readonly IAdminAccesService _accesService;
    private readonly IModerationAnnoncesRepository _repository;
    private readonly INotificationModerationService _notificationService;
    private readonly TimeProvider _timeProvider;

    public ModerationAnnoncesService(
        IAdminAccesService accesService,
        IModerationAnnoncesRepository repository,
        INotificationModerationService notificationService,
        TimeProvider timeProvider)
    {
        _accesService = accesService;
        _repository = repository;
        _notificationService = notificationService;
        _timeProvider = timeProvider;
    }

    public async Task<PageAnnoncesSignalees> ListAsync(
        string currentIdentityUserId,
        string? recherche,
        string? statut,
        int page,
        int taillePage,
        CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        ValidationModerationAdmin.ValiderPagination(page, taillePage);

        var criteres = new RechercheAnnoncesSignalees(
            ValidationModerationAdmin.NormaliserRecherche(recherche),
            ParserStatut(statut),
            page,
            taillePage);

        return await _repository.ListAsync(criteres, cancellationToken);
    }

    public async Task<AnnonceSignaleeDetail> GetDetailAsync(
        string currentIdentityUserId,
        int bienId,
        CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        if (bienId <= 0)
        {
            throw new ModerationNotFoundException(RessourceModeration.Annonce, "Annonce introuvable.");
        }

        return await _repository.GetDetailAsync(bienId, cancellationToken)
            ?? throw new ModerationNotFoundException(RessourceModeration.Annonce, "Annonce introuvable.");
    }

    public async Task<DecisionModeration> RetirerAnnonceAsync(
        string currentIdentityUserId,
        int bienId,
        string? motif,
        CancellationToken cancellationToken = default)
    {
        var admin = await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        string motifValide = ValidationModerationAdmin.ValiderMotifObligatoire(
            motif,
            RegleModerationInvalide.MotifObligatoire);

        var resultat = await ExecuterRetraitAsync(
            admin.Id,
            bienId,
            motifValide,
            traiterDejaRetireeCommeNotFound: false,
            cancellationToken);

        return resultat.Decision;
    }

    public async Task<ResultatRetraitAnnonceAdmin> RetirerAnnonceSansSignalementAsync(
        string currentIdentityUserId,
        int bienId,
        string? motif,
        CancellationToken cancellationToken = default)
    {
        var admin = await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        string motifValide = ValiderMotifFacultatif(motif);
        return await ExecuterRetraitAsync(
            admin.Id,
            bienId,
            motifValide,
            traiterDejaRetireeCommeNotFound: true,
            cancellationToken);
    }

    private async Task<ResultatRetraitAnnonceAdmin> ExecuterRetraitAsync(
        int adminId,
        int bienId,
        string motifValide,
        bool traiterDejaRetireeCommeNotFound,
        CancellationToken cancellationToken)
    {
        if (bienId <= 0)
        {
            throw new ModerationNotFoundException(RessourceModeration.Annonce, "Annonce introuvable.");
        }

        var sortie = await _repository.RetirerAnnonceAsync(
            bienId,
            adminId,
            motifValide,
            _timeProvider.GetUtcNow(),
            cancellationToken);

        if (sortie.Resultat == ResultatRetraitAnnonce.AnnonceIntrouvable
            || (sortie.Resultat == ResultatRetraitAnnonce.DejaRetiree && traiterDejaRetireeCommeNotFound))
        {
            throw new ModerationNotFoundException(RessourceModeration.Annonce, "Annonce introuvable.");
        }

        if (sortie.Resultat == ResultatRetraitAnnonce.DejaRetiree)
        {
            throw new ModerationConflitException(
                ConflitModeration.AnnonceDejaRetiree,
                "Cette annonce a déjà été retirée par la modération.",
                sortie.Decision);
        }

        if (!string.IsNullOrWhiteSpace(sortie.EmailAnnonceur))
        {
            await _notificationService.NotifierRetraitAnnonceAsync(
                sortie.EmailAnnonceur,
                sortie.PrenomAnnonceur ?? string.Empty,
                sortie.TitreAnnonce ?? string.Empty,
                motifValide);
        }

        return new ResultatRetraitAnnonceAdmin(adminId, bienId, sortie.AgenceId, sortie.Decision!);
    }

    private static string ValiderMotifFacultatif(string? motif)
    {
        string nettoye = (motif ?? string.Empty).Trim();
        if (nettoye.Length == 0)
        {
            return ReglesAnnoncesAdmin.MotifSuppressionDirecte;
        }

        if (nettoye.Length > ReglesModerationAdmin.LongueurMaxMotif)
        {
            throw new ModerationValidationException(
                RegleModerationInvalide.TexteTropLong,
                $"Le texte ne peut pas dépasser {ReglesModerationAdmin.LongueurMaxMotif} caractères.");
        }

        return nettoye;
    }

    private static StatutAnnonceModeration ParserStatut(string? raw) =>
        (raw ?? "a_examiner").Trim().ToLowerInvariant() switch
        {
            "" or "a_examiner" => StatutAnnonceModeration.AExaminer,
            "retirees" => StatutAnnonceModeration.Retiree,
            _ => throw new ModerationValidationException(
                RegleModerationInvalide.FiltreInvalide,
                "Filtre de statut d'annonce invalide."),
        };
}
