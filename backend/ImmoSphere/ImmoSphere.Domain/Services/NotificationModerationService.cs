using System.Globalization;
using System.Net;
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
        EnvoyerAsync(
            email,
            "Avertissement de modération — ImmoSphere",
            $"""
             <h2>Bonjour {WebUtility.HtmlEncode(prenom)},</h2>
             <p>L'équipe de modération ImmoSphere vous adresse un avertissement concernant votre compte :</p>
             <blockquote>{WebUtility.HtmlEncode(message)}</blockquote>
             <p>Votre compte reste actif. Merci de veiller au respect des conditions d'utilisation.</p>
             """);

    public Task NotifierSuspensionAsync(
        string email,
        string prenom,
        TypeSuspension type,
        DateTimeOffset? dateFinUtc,
        string motif)
    {
        string detailDuree = type == TypeSuspension.Temporaire && dateFinUtc.HasValue
            ? $"Votre compte est suspendu temporairement jusqu'au <strong>{dateFinUtc.Value.ToUniversalTime().ToString("dd/MM/yyyy HH:mm 'UTC'", CultureInfo.InvariantCulture)}</strong>."
            : "Votre compte a été suspendu de manière <strong>définitive</strong>.";

        return EnvoyerAsync(
            email,
            "Suspension de votre compte ImmoSphere",
            $"""
             <h2>Bonjour {WebUtility.HtmlEncode(prenom)},</h2>
             <p>{detailDuree}</p>
             <p><strong>Motif :</strong> {WebUtility.HtmlEncode(motif)}</p>
             <p>Pendant cette suspension, l'accès à votre compte et aux services ImmoSphere est désactivé.</p>
             """);
    }

    public Task NotifierReactivationAsync(string email, string prenom) =>
        EnvoyerAsync(
            email,
            "Réactivation de votre compte ImmoSphere",
            $"""
             <h2>Bonjour {WebUtility.HtmlEncode(prenom)},</h2>
             <p>Votre compte ImmoSphere a été réactivé par l'équipe d'administration.</p>
             <p>Toutes vos informations ont été conservées et vous pouvez de nouveau vous connecter.</p>
             """);

    public Task NotifierRetraitAnnonceAsync(string email, string prenom, string titreAnnonce, string motif) =>
        EnvoyerAsync(
            email,
            "Retrait d'une annonce par la modération — ImmoSphere",
            $"""
             <h2>Bonjour {WebUtility.HtmlEncode(prenom)},</h2>
             <p>Votre annonce <strong>{WebUtility.HtmlEncode(titreAnnonce)}</strong> a été retirée de la plateforme par l'équipe de modération.</p>
             <p><strong>Motif :</strong> {WebUtility.HtmlEncode(motif)}</p>
             <p>Elle n'est plus visible dans les recherches ni accessible par son lien public.</p>
             """);

    public Task NotifierSuppressionAvisAsync(string email, string prenom, string profilEvalueNom, string motif) =>
        EnvoyerAsync(
            email,
            "Suppression d'un avis par la modération — ImmoSphere",
            $"""
             <h2>Bonjour {WebUtility.HtmlEncode(prenom)},</h2>
             <p>L'avis que vous avez publié concernant <strong>{WebUtility.HtmlEncode(profilEvalueNom)}</strong> a été supprimé par l'équipe de modération.</p>
             <p><strong>Motif :</strong> {WebUtility.HtmlEncode(motif)}</p>
             <p>Merci de respecter nos conditions d'utilisation lors de vos publications.</p>
             """);

    private async Task EnvoyerAsync(string email, string sujet, string contenu)
    {
        try
        {
            await _emailService.SendEmailAsync(email, sujet, contenu);
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Échec de l'envoi de l'e-mail de modération : {Erreur}", exception.GetType().Name);
        }
    }
}
