using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Notifications par e-mail liées aux décisions de modération (UC 32, 33, 34).</summary>
public interface INotificationModerationService
{
    Task NotifierAvertissementAsync(string email, string prenom, string message);

    Task NotifierSuspensionAsync(
        string email,
        string prenom,
        TypeSuspension type,
        DateTimeOffset? dateFinUtc,
        string motif);

    Task NotifierReactivationAsync(string email, string prenom);

    Task NotifierRetraitAnnonceAsync(string email, string prenom, string titreAnnonce, string motif);

    Task NotifierSuppressionAvisAsync(string email, string prenom, string profilEvalueNom, string motif);
}
