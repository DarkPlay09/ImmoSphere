using ImmoSphere.Domain.Core.Abonnement;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Vérifie l'accès aux fonctionnalités Premium (notamment la modification d'images par IA, A4)
/// à partir de l'abonnement actif de l'agence (pour tout agent rattaché) ou du particulier.
/// </summary>
public sealed class VerificationAccesPremiumService : IVerificationAccesPremiumService
{
    private readonly IAbonnementPersonnelRepository _repository;
    private readonly ConfigurationAnnonces _configuration;
    private readonly TimeProvider _timeProvider;

    public VerificationAccesPremiumService(
        IAbonnementPersonnelRepository repository,
        ConfigurationAnnonces configuration,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _configuration = configuration;
        _timeProvider = timeProvider;
    }

    public async Task<StatutFonctionnalitesCompte> GetStatutCompteAsync(
        string identityUserId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);

        var compte = await _repository.FindCompteAsync(identityUserId, cancellationToken);
        if (compte is null)
        {
            return new StatutFonctionnalitesCompte(
                EstPremium: false,
                NomFormule: null,
                Fonctionnalites: RegleAbonnementAgence.Fonctionnalites(_configuration, null),
                EstMembreAgence: false,
                EstGestionnaireAgence: false);
        }

        var aujourdHui = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var souscription = await _repository.FindSouscriptionActivePourCompteAsync(compte, aujourdHui, cancellationToken);
        string? nomFormule = souscription?.NomFormule;

        return new StatutFonctionnalitesCompte(
            EstPremium: RegleAbonnementAgence.EstFormulePremium(nomFormule),
            NomFormule: nomFormule,
            Fonctionnalites: RegleAbonnementAgence.Fonctionnalites(_configuration, nomFormule),
            EstMembreAgence: compte.AgenceId is not null,
            EstGestionnaireAgence: compte.EstGestionnaireAgence);
    }

    public async Task<bool> PeutModifierLesImagesParIaAsync(
        string identityUserId,
        CancellationToken cancellationToken)
    {
        var statut = await GetStatutCompteAsync(identityUserId, cancellationToken);
        return statut.Fonctionnalites.RetouchePhotoIa;
    }
}
