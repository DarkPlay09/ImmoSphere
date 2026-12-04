using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Abonnement de l'agence du gestionnaire (UC26, US 26.7) : formule en cours, limite d'annonces et utilisation.
/// Réutilise le modèle existant (formules <c>abonnement</c> et <c>souscription</c>) et la limite du quota de création.
/// </summary>
public sealed class AbonnementAgenceService : IAbonnementAgenceService
{
    private readonly IGestionAgenceRepository _gestionRepository;
    private readonly IAbonnementAgenceRepository _abonnementRepository;
    private readonly ConfigurationAnnonces _configuration;
    private readonly TimeProvider _timeProvider;

    public AbonnementAgenceService(
        IGestionAgenceRepository gestionRepository,
        IAbonnementAgenceRepository abonnementRepository,
        ConfigurationAnnonces configuration,
        TimeProvider timeProvider)
    {
        _gestionRepository = gestionRepository;
        _abonnementRepository = abonnementRepository;
        _configuration = configuration;
        _timeProvider = timeProvider;
    }

    public async Task<AbonnementAgence> GetAbonnementAsync(string identityUserId, CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        var aujourdHui = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        var souscription = await _abonnementRepository.FindSouscriptionActiveAsync(agenceId, aujourdHui, cancellationToken);
        var capacites = await _abonnementRepository.GetCapacitesAsync(agenceId, cancellationToken);

        return new AbonnementAgence(
            souscription,
            RegleAbonnementAgence.LimiteAnnonces(_configuration, souscription?.NomFormule),
            capacites);
    }
}
