using System.Net;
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
        EnvoyerAsync(
            email,
            "Vous avez rejoint une agence sur ImmoSphere",
            $"""
             <h2>Bonjour {WebUtility.HtmlEncode(prenom)},</h2>
             <p>
                 Vous faites désormais partie de l'équipe de
                 <strong>{WebUtility.HtmlEncode(nomAgence)}</strong> sur ImmoSphere.
             </p>
             <p>Vous pouvez dès à présent gérer vos annonces au nom de l'agence.</p>
             <p>Si ce rattachement vous semble être une erreur, contactez l'agence.</p>
             """);

    public Task NotifierRetraitAsync(string email, string prenom, string nomAgence) =>
        EnvoyerAsync(
            email,
            "Vous ne faites plus partie d'une agence sur ImmoSphere",
            $"""
             <h2>Bonjour {WebUtility.HtmlEncode(prenom)},</h2>
             <p>
                 Vous avez été retiré de l'équipe de
                 <strong>{WebUtility.HtmlEncode(nomAgence)}</strong> sur ImmoSphere.
             </p>
             <p>Votre compte professionnel reste actif.</p>
             <p>Si ce retrait vous semble être une erreur, contactez l'agence.</p>
             """);

    public Task NotifierPromotionGestionnaireAsync(string email, string prenom, string nomAgence) =>
        EnvoyerAsync(
            email,
            "Vous êtes maintenant gestionnaire d'une agence sur ImmoSphere",
            $"""
             <h2>Bonjour {WebUtility.HtmlEncode(prenom)},</h2>
             <p>
                 Vous êtes désormais agent gestionnaire de
                 <strong>{WebUtility.HtmlEncode(nomAgence)}</strong> sur ImmoSphere.
             </p>
             <p>
                 Vous pouvez gérer le profil de l'agence, son équipe, ses annonces, ses rendez-vous,
                 ses avis et son abonnement depuis l'espace de gestion de l'agence.
             </p>
             <p>Si ce changement vous semble être une erreur, contactez l'agence.</p>
             """);

    private async Task EnvoyerAsync(string email, string sujet, string contenu)
    {
        try
        {
            await _emailService.SendEmailAsync(email, sujet, contenu);
        }
        catch (Exception exception)
        {
            // Pas d'adresse dans le journal : le type d'erreur suffit pour diagnostiquer.
            _logger.LogWarning("Échec de l'e-mail de l'équipe d'agence : {Erreur}", exception.GetType().Name);
        }
    }
}
