using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Règles métier de la vue administrateur « Toutes les annonces » (KAN-450) :
/// filtrage/pagination côté base et suppression sans signalement en réutilisant la modération UC 33 (D6).
/// </summary>
public sealed class AnnoncesAdminService : IAnnoncesAdminService
{
    private readonly IAdminAccesService _accesService;
    private readonly IAnnoncesAdminRepository _repository;
    private readonly IModerationAnnoncesService _moderationService;
    private readonly ILogger<AnnoncesAdminService> _logger;

    public AnnoncesAdminService(
        IAdminAccesService accesService,
        IAnnoncesAdminRepository repository,
        IModerationAnnoncesService moderationService,
        ILogger<AnnoncesAdminService> logger)
    {
        _accesService = accesService;
        _repository = repository;
        _moderationService = moderationService;
        _logger = logger;
    }

    public async Task<PageAnnoncesAdmin> ListAsync(
        string currentIdentityUserId,
        FiltresAnnoncesAdmin filtres,
        CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        ValidationModerationAdmin.ValiderPagination(filtres.Page, filtres.TaillePage);

        if (filtres.AgenceId is <= 0)
        {
            throw new ModerationValidationException(
                RegleModerationInvalide.FiltreInvalide,
                "Filtre d'agence invalide.");
        }

        var criteres = new RechercheAnnoncesAdmin(
            ValidationModerationAdmin.NormaliserRecherche(filtres.Recherche),
            ParserEtat(filtres.Etat),
            filtres.AgenceId,
            ParserSignalement(filtres.Signalement),
            filtres.Page,
            filtres.TaillePage);

        return await _repository.ListAsync(criteres, cancellationToken);
    }

    public async Task<DecisionModeration> SupprimerAnnonceAsync(
        string currentIdentityUserId,
        int bienId,
        string? motif,
        CancellationToken cancellationToken = default)
    {
        var resultat = await _moderationService.RetirerAnnonceSansSignalementAsync(
            currentIdentityUserId,
            bienId,
            motif,
            cancellationToken);

        _logger.LogInformation(
            "Annonce {BienId} supprimée sans signalement par l'administrateur {AdminId} (agence {AgenceId}) le {DateTraitementUtc}.",
            resultat.BienId,
            resultat.AdminId,
            resultat.AgenceId,
            resultat.Decision.DateTraitementUtc);

        return resultat.Decision;
    }

    private static FiltreEtatAnnonceAdmin ParserEtat(string? raw) =>
        (raw ?? "tous").Trim().ToLowerInvariant() switch
        {
            "" or "tous" => FiltreEtatAnnonceAdmin.Tous,
            ReglesAnnoncesAdmin.CodeEtatPubliee => FiltreEtatAnnonceAdmin.Publiee,
            ReglesAnnoncesAdmin.CodeEtatBrouillon => FiltreEtatAnnonceAdmin.Brouillon,
            ReglesAnnoncesAdmin.CodeEtatSousOption => FiltreEtatAnnonceAdmin.SousOption,
            ReglesAnnoncesAdmin.CodeEtatVendu => FiltreEtatAnnonceAdmin.Vendu,
            ReglesAnnoncesAdmin.CodeEtatLoue => FiltreEtatAnnonceAdmin.Loue,
            ReglesAnnoncesAdmin.CodeEtatArchive => FiltreEtatAnnonceAdmin.Archive,
            ReglesAnnoncesAdmin.CodeEtatRetiree => FiltreEtatAnnonceAdmin.Retiree,
            _ => throw new ModerationValidationException(
                RegleModerationInvalide.FiltreInvalide,
                "Filtre d'état d'annonce invalide."),
        };

    private static FiltreSignalementAnnonce ParserSignalement(string? raw) =>
        (raw ?? "tous").Trim().ToLowerInvariant() switch
        {
            "" or "tous" => FiltreSignalementAnnonce.Tous,
            "signalees" => FiltreSignalementAnnonce.Signalees,
            "non_signalees" => FiltreSignalementAnnonce.NonSignalees,
            _ => throw new ModerationValidationException(
                RegleModerationInvalide.FiltreInvalide,
                "Filtre de signalement invalide."),
        };
}
