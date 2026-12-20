using ImmoSphere.Domain.Core.ConditionsUtilisation;
using ImmoSphere.Domain.Core.Faq;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Règles des conditions d'utilisation (UC 36) : le brouillon n'est jamais public,
/// la publication exige un texte français non vide, le public lit sa langue avec repli sur le français.
/// </summary>
public sealed class ConditionsUtilisationService : IConditionsUtilisationService
{
    private readonly IAdminAccesService _accesService;
    private readonly IConditionsUtilisationRepository _repository;
    private readonly TimeProvider _timeProvider;

    public ConditionsUtilisationService(
        IAdminAccesService accesService,
        IConditionsUtilisationRepository repository,
        TimeProvider timeProvider)
    {
        _accesService = accesService;
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public Task<ConditionsUtilisationPubliees?> GetPublieesAsync(
        string? langue,
        CancellationToken cancellationToken = default) =>
        _repository.GetPublieesAsync(LanguesFaq.Normaliser(langue), cancellationToken);

    public async Task<EtatConditionsUtilisation> GetEtatAsync(
        string currentIdentityUserId,
        CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        return await _repository.GetEtatAsync(cancellationToken);
    }

    public async Task<VersionConditionsUtilisation> EnregistrerBrouillonAsync(
        string currentIdentityUserId,
        IReadOnlyDictionary<string, string?>? contenus,
        CancellationToken cancellationToken = default)
    {
        var admin = await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        var sanitized = contenus?.ToDictionary(
            kv => kv.Key,
            kv => RichTextSanitizer.Sanitize(kv.Value, allowColors: true));
        var textes = ValidationTextesMultilingues.Nettoyer(sanitized, ReglesConditionsUtilisation.LongueurMaxContenu);
        ExigerTexteFrancais(textes);

        return await _repository.EnregistrerBrouillonAsync(admin.Id, textes, _timeProvider.GetUtcNow(), cancellationToken);
    }

    public async Task<VersionConditionsUtilisation> PublierAsync(
        string currentIdentityUserId,
        CancellationToken cancellationToken = default)
    {
        var admin = await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        var (resultat, version) = await _repository.PublierBrouillonAsync(admin.Id, _timeProvider.GetUtcNow(), cancellationToken);

        return resultat switch
        {
            ResultatPublicationConditions.Publiee => version!,
            ResultatPublicationConditions.TexteFrancaisVide => throw TexteFrancaisObligatoire(),
            _ => throw new BrouillonConditionsAbsentException(),
        };
    }

    private static void ExigerTexteFrancais(IReadOnlyDictionary<string, string> textes)
    {
        if (!textes.ContainsKey(LanguesFaq.Francais))
        {
            throw TexteFrancaisObligatoire();
        }
    }

    private static ContenuAdminInvalideException TexteFrancaisObligatoire() => new(
        RegleContenuAdmin.ConditionsTexteObligatoire,
        "Le texte français des conditions d'utilisation est obligatoire.");
}
