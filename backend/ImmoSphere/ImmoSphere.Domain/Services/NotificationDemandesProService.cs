using System.Net;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// E-mail envoyé au demandeur après la décision sur sa demande professionnelle (règle 4).
/// Aucune donnée personnelle n'est inscrite dans les journaux.
/// </summary>
public sealed class NotificationDemandesProService : INotificationDemandesProService
{
    private readonly IEmailService _emailService;
    private readonly ILogger<NotificationDemandesProService> _logger;

    public NotificationDemandesProService(
        IEmailService emailService,
        ILogger<NotificationDemandesProService> logger)
    {
        _emailService = emailService;
        _logger = logger;
    }

    public async Task NotifierDecisionAsync(
        string email,
        string prenom,
        TypeDemandePro type,
        string entiteNom,
        DecisionDemandePro decision)
    {
        string objetDemande = type == TypeDemandePro.CreationAgence
            ? $"de création de l'agence <strong>{WebUtility.HtmlEncode(entiteNom)}</strong>"
            : "de vérification de votre compte notaire";

        string corps = decision.Statut == StatutDemandePro.Acceptee
            ? $"<p>Votre demande {objetDemande} a été <strong>acceptée</strong> par l'équipe d'administration.</p>"
            : $"""
               <p>Votre demande {objetDemande} a été <strong>refusée</strong> par l'équipe d'administration.</p>
               <p><strong>Motif :</strong> {WebUtility.HtmlEncode(decision.Motif ?? string.Empty)}</p>
               """;

        try
        {
            await _emailService.SendEmailAsync(
                email,
                "Décision sur votre demande professionnelle — ImmoSphere",
                $"<h2>Bonjour {WebUtility.HtmlEncode(prenom)},</h2>{corps}");
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Échec de l'envoi de l'e-mail de décision : {Erreur}", exception.GetType().Name);
        }
    }
}
