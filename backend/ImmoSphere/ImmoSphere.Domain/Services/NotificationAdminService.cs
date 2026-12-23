using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// E-mails envoyés lors de l'attribution ou du retrait des droits administrateur (UC35).
/// Un échec d'envoi ne remet pas en cause la décision : il est journalisé sans donnée personnelle.
/// </summary>
public sealed class NotificationAdminService : INotificationAdminService
{
    private readonly IEmailService _emailService;
    private readonly ILogger<NotificationAdminService> _logger;

    public NotificationAdminService(IEmailService emailService, ILogger<NotificationAdminService> logger)
    {
        _emailService = emailService;
        _logger = logger;
    }

    public Task NotifierAttributionAsync(string email, string prenom) =>
        EnvoyerAsync(email, new EmailMessage(EmailType.AdminGranted) { FirstName = prenom });

    public Task NotifierRetraitAsync(string email, string prenom) =>
        EnvoyerAsync(email, new EmailMessage(EmailType.AdminRemoved) { FirstName = prenom });

    private async Task EnvoyerAsync(string email, EmailMessage message)
    {
        try
        {
            await _emailService.SendEmailAsync(email, message);
        }
        catch (Exception exception)
        {
            // Aucune adresse ni nom dans les journaux (règle 4).
            _logger.LogWarning("Échec de l'envoi de l'e-mail d'administration : {Erreur}", exception.GetType().Name);
        }
    }
}
