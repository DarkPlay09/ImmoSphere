using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Abonnement de l'agence du gestionnaire (UC26, US 26.7 + UC24) : formule en cours, catalogue des formules,
/// résiliation immédiate et limite d'annonces alignée sur le quota de création.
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
        return await BuildAbonnementAsync(agenceId, AujourdHui(), cancellationToken);
    }

    public async Task<IReadOnlyList<FormuleAbonnementDisponible>> GetFormulesAsync(string identityUserId, CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        var souscriptionActive = await _abonnementRepository.FindSouscriptionActiveAsync(agenceId, AujourdHui(), cancellationToken);
        var formules = await _abonnementRepository.GetFormulesAsync(cancellationToken);

        return formules
            .Where(formule => RegleAbonnementAgence.EstFormuleProposee(formule.Nom))
            .OrderBy(formule => formule.Prix)
            .Select(formule => new FormuleAbonnementDisponible(
                formule.Id,
                formule.Nom,
                formule.DureeJours,
                RegleAbonnementAgence.LimiteAnnonces(_configuration, formule.Nom),
                EstFormuleActuelle(formule, souscriptionActive),
                formule.Prix,
                RegleAbonnementAgence.Fonctionnalites(_configuration, formule.Nom)))
            .ToList();
    }

    public async Task<AbonnementAgence> ResilierAbonnementAsync(string identityUserId, CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        var aujourdHui = AujourdHui();

        var resultat = await _abonnementRepository.ResilierSouscriptionActiveAsync(agenceId, aujourdHui, cancellationToken);
        if (resultat == ResultatResiliationSouscription.DejaResiliee)
        {
            throw new AbonnementDejaResilieException();
        }

        if (resultat == ResultatResiliationSouscription.AucuneSouscriptionActive)
        {
            throw new AucunAbonnementActifException();
        }

        return await BuildAbonnementAsync(agenceId, aujourdHui, cancellationToken);
    }

    private async Task<AbonnementAgence> BuildAbonnementAsync(int agenceId, DateOnly aujourdHui, CancellationToken cancellationToken)
    {
        var souscription = await _abonnementRepository.FindSouscriptionActiveAsync(agenceId, aujourdHui, cancellationToken)
            ?? await _abonnementRepository.FindSouscriptionResilieeAsync(agenceId, aujourdHui, cancellationToken);
        var capacites = await _abonnementRepository.GetCapacitesAsync(agenceId, cancellationToken);

        // Effet immédiat sur le quota : une souscription résiliée n'est plus active (même règle que BienRepository).
        string? formuleActive = souscription is { EstActive: true } ? souscription.NomFormule : null;

        return new AbonnementAgence(
            souscription,
            RegleAbonnementAgence.LimiteAnnonces(_configuration, formuleActive),
            capacites,
            RegleAbonnementAgence.Fonctionnalites(_configuration, formuleActive),
            RegleAbonnementAgence.LimiteAnnonces(_configuration, null)!.Value);
    }

    private DateOnly AujourdHui() => DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

    private static bool EstFormuleActuelle(FormuleAbonnement formule, SouscriptionAgence? souscriptionActive)
    {
        if (souscriptionActive is not { EstActive: true })
        {
            return false;
        }

        if (RegleAbonnementAgence.EstFormulePremium(formule.Nom)
            && RegleAbonnementAgence.EstFormulePremium(souscriptionActive.NomFormule))
        {
            return true;
        }

        return souscriptionActive.FormuleId.HasValue
            ? souscriptionActive.FormuleId.Value == formule.Id
            : string.Equals(souscriptionActive.NomFormule, formule.Nom, StringComparison.OrdinalIgnoreCase);
    }
}
