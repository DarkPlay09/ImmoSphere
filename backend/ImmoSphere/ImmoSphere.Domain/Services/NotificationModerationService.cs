using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// E-mails envoyés aux personnes concernées lors d'une décision de modération (règle 4).
/// Aucune donnée personnelle n'est inscrite dans les journaux.
/// </summary>
public sealed class NotificationModerationService : INotificationModerationService
{
    private readonly IEmailService _emailService;
    private readonly ILogger<NotificationModerationService> _logger;

    public NotificationModerationService(
        IEmailService emailService,
        ILogger<NotificationModerationService> logger)
    {
        _emailService = emailService;
        _logger = logger;
    }

    public Task NotifierAvertissementAsync(string email, string prenom, string message) =>
        EnvoyerAsync(email, new EmailMessage(EmailType.Warning) { FirstName = prenom, Reason = message });

    public Task NotifierSuspensionAsync(
        string email, string prenom, TypeSuspension type, DateTimeOffset? dateFinUtc, string motif)
    {
        var template = type == TypeSuspension.Temporaire && dateFinUtc.HasValue
            ? EmailType.TemporarySuspension
            : EmailType.PermanentSuspension;

        return EnvoyerAsync(email, new EmailMessage(template)
        {
            FirstName = prenom,
            Reason = motif,
            UntilUtc = dateFinUtc?.UtcDateTime
        });
    }

    public Task NotifierReactivationAsync(string email, string prenom) =>
        EnvoyerAsync(email, new EmailMessage(EmailType.AccountRestored) { FirstName = prenom });

    public Task NotifierRetraitAnnonceAsync(string email, string prenom, string titreAnnonce, string motif) =>
        EnvoyerAsync(email, new EmailMessage(EmailType.ListingRemoved)
        {
            FirstName = prenom, Name = titreAnnonce, Reason = motif
        });

    public Task NotifierSuppressionAvisAsync(string email, string prenom, string profilEvalueNom, string motif) =>
        EnvoyerAsync(email, new EmailMessage(EmailType.ReviewRemoved)
        {
            FirstName = prenom, Name = profilEvalueNom, Reason = motif
        });

    private async Task EnvoyerAsync(string email, EmailMessage message)
    {
        try
        {
            await _emailService.SendEmailAsync(email, message);
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Échec de l'envoi de l'e-mail de modération : {Erreur}", exception.GetType().Name);
        }
    }
}
