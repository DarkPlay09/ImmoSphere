using System.Net;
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
        EnvoyerAsync(
            email,
            "Vous êtes désormais administrateur sur ImmoSphere",
            $"""
             <h2>Bonjour {WebUtility.HtmlEncode(prenom)},</h2>
             <p>
                 Les droits d'<strong>administrateur</strong> vous ont été attribués sur la plateforme ImmoSphere.
             </p>
             <p>Vous pouvez dès à présent accéder à l'espace d'administration depuis votre compte.</p>
             <p>Si cette attribution vous semble être une erreur, contactez un autre administrateur.</p>
             """);

    public Task NotifierRetraitAsync(string email, string prenom) =>
        EnvoyerAsync(
            email,
            "Vos droits administrateur sur ImmoSphere ont été retirés",
            $"""
             <h2>Bonjour {WebUtility.HtmlEncode(prenom)},</h2>
             <p>
                 Vos droits d'<strong>administrateur</strong> sur la plateforme ImmoSphere ont été retirés.
             </p>
             <p>Votre compte utilisateur reste actif et conservé.</p>
             <p>Si ce changement vous semble être une erreur, contactez l'équipe d'administration.</p>
             """);

    private async Task EnvoyerAsync(string email, string sujet, string contenu)
    {
        try
        {
            await _emailService.SendEmailAsync(email, sujet, contenu);
        }
        catch (Exception exception)
        {
            // Aucune adresse ni nom dans les journaux (règle 4).
            _logger.LogWarning("Échec de l'envoi de l'e-mail d'administration : {Erreur}", exception.GetType().Name);
        }
    }
}
