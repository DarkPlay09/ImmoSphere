using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Profil de l'agence de l'agent gestionnaire (UC26, US 26.1).
/// Le logo réutilise le stockage des médias des biens et la même taille maximale que leurs photos.
/// </summary>
public sealed class GestionAgenceService : IGestionAgenceService
{
    /// <summary>Dossier du logo, servi par l'API comme les photos des biens.</summary>
    public const string RepertoireLogos = "uploads/agences";

    private readonly IGestionAgenceRepository _repository;
    private readonly IBienAssetStorage _storage;
    private readonly ConfigurationAnnonces _configuration;
    private readonly TimeProvider _timeProvider;

    public GestionAgenceService(
        IGestionAgenceRepository repository,
        IBienAssetStorage storage,
        ConfigurationAnnonces configuration,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _storage = storage;
        _configuration = configuration;
        _timeProvider = timeProvider;
    }

    public async Task<ProfilGestionAgence> GetProfilAsync(string identityUserId, CancellationToken cancellationToken)
    {
        int agenceId = await GetAgenceDuGestionnaireAsync(identityUserId, cancellationToken);
        return await LireProfilAsync(agenceId, cancellationToken);
    }

    public async Task<ProfilGestionAgence> UpdateProfilAsync(
        string identityUserId,
        ModificationProfilAgence modification,
        CancellationToken cancellationToken)
    {
        int agenceId = await GetAgenceDuGestionnaireAsync(identityUserId, cancellationToken);
        var profil = ProfilAgenceValidator.Normaliser(modification, _timeProvider.GetUtcNow().Year);

        if (!await _repository.UpdateProfilAsync(agenceId, profil, cancellationToken))
        {
            throw new AgenceNotFoundException(agenceId);
        }

        return await LireProfilAsync(agenceId, cancellationToken);
    }

    public async Task<ProfilGestionAgence> ReplaceLogoAsync(
        string identityUserId,
        ReadOnlyMemory<byte> contenu,
        string contentType,
        CancellationToken cancellationToken)
    {
        int agenceId = await GetAgenceDuGestionnaireAsync(identityUserId, cancellationToken);
        if (contenu.Length > _configuration.TaillePhotoMaximumOctets)
        {
            throw new ProfilAgenceInvalideException(RegleProfilAgence.LogoTropVolumineux, "Le logo est trop volumineux.");
        }

        string extension = ImageRaster.DetecterExtension(contenu.Span, contentType)
            ?? throw new ProfilAgenceInvalideException(
                RegleProfilAgence.LogoInvalide, "Le logo doit être une image PNG, JPEG ou WebP.");

        string chemin = await _storage.SaveAsync(agenceId, RepertoireLogos, contenu, extension, cancellationToken);
        await RemplacerLogoAsync(agenceId, chemin, cancellationToken);
        return await LireProfilAsync(agenceId, cancellationToken);
    }

    public async Task<ProfilGestionAgence> DeleteLogoAsync(string identityUserId, CancellationToken cancellationToken)
    {
        int agenceId = await GetAgenceDuGestionnaireAsync(identityUserId, cancellationToken);
        await RemplacerLogoAsync(agenceId, null, cancellationToken);
        return await LireProfilAsync(agenceId, cancellationToken);
    }

    /// <summary>Refuse un utilisateur qui n'est pas gestionnaire ou qui n'a pas d'agence.</summary>
    private async Task<int> GetAgenceDuGestionnaireAsync(string identityUserId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);

        var gestionnaire = await _repository.FindGestionnaireAsync(identityUserId, cancellationToken);
        if (gestionnaire is not { EstGestionnaire: true })
        {
            throw new AgenceManagerRequiredException();
        }

        return gestionnaire.AgenceId ?? throw new AgenceNonRattacheeException();
    }

    private async Task<ProfilGestionAgence> LireProfilAsync(int agenceId, CancellationToken cancellationToken) =>
        await _repository.GetProfilAsync(agenceId, cancellationToken) ?? throw new AgenceNotFoundException(agenceId);

    /// <summary>Enregistre le nouveau chemin puis supprime l'ancien fichier (l'inverse en cas d'échec).</summary>
    private async Task RemplacerLogoAsync(int agenceId, string? chemin, CancellationToken cancellationToken)
    {
        string? ancien;
        try
        {
            ancien = await _repository.ReplaceLogoAsync(agenceId, chemin, cancellationToken);
        }
        catch
        {
            if (chemin is not null)
            {
                await _storage.DeleteAsync(chemin, CancellationToken.None);
            }

            throw;
        }

        // Seuls les fichiers déposés par l'espace de gestion sont supprimés (pas les logos de démonstration).
        if (ancien is not null && ancien.StartsWith($"/{RepertoireLogos}/", StringComparison.Ordinal))
        {
            await _storage.DeleteAsync(ancien, cancellationToken);
        }
    }
}
