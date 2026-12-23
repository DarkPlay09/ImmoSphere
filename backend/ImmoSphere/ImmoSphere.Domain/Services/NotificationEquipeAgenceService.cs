using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// E-mails envoyés à un agent ajouté à une équipe ou retiré (UC27), dans le style des e-mails existants.
/// Un échec d'envoi ne remet pas en cause la modification de l'équipe : il est seulement journalisé.
/// </summary>
public sealed class NotificationEquipeAgenceService : INotificationEquipeAgence
{
    private readonly IEmailService _emailService;
    private readonly ILogger<NotificationEquipeAgenceService> _logger;

    public NotificationEquipeAgenceService(IEmailService emailService, ILogger<NotificationEquipeAgenceService> logger)
    {
        _emailService = emailService;
        _logger = logger;
    }

    public Task NotifierRattachementAsync(string email, string prenom, string nomAgence) =>
        EnvoyerAsync(email, new EmailMessage(EmailType.AgencyJoined) { FirstName = prenom, Name = nomAgence });

    public Task NotifierRetraitAsync(string email, string prenom, string nomAgence) =>
        EnvoyerAsync(email, new EmailMessage(EmailType.AgencyLeft) { FirstName = prenom, Name = nomAgence });

    public Task NotifierPromotionGestionnaireAsync(string email, string prenom, string nomAgence) =>
        EnvoyerAsync(email, new EmailMessage(EmailType.AgencyManager) { FirstName = prenom, Name = nomAgence });

    private async Task EnvoyerAsync(string email, EmailMessage message)
    {
        try
        {
            await _emailService.SendEmailAsync(email, message);
        }
        catch (Exception exception)
        {
            // Pas d'adresse dans le journal : le type d'erreur suffit pour diagnostiquer.
            _logger.LogWarning("Échec de l'e-mail de l'équipe d'agence : {Erreur}", exception.GetType().Name);
        }
    }
}
