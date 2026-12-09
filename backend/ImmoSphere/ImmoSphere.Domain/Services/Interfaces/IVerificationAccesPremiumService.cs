using ImmoSphere.Domain.Core.Abonnement;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Point unique de vérification de l'accès aux fonctionnalités Premium (ex. modification d'images par IA).</summary>
public interface IVerificationAccesPremiumService
{
    Task<StatutFonctionnalitesCompte> GetStatutCompteAsync(string identityUserId, CancellationToken cancellationToken);

    Task<bool> PeutModifierLesImagesParIaAsync(string identityUserId, CancellationToken cancellationToken);
}
