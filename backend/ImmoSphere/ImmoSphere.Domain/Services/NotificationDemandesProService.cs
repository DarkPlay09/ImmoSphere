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
        var accepted = decision.Statut == StatutDemandePro.Acceptee;
        EmailType template;
        if (type == TypeDemandePro.CreationAgence)
            template = accepted ? EmailType.AgencyApproved : EmailType.AgencyRejected;
        else
            template = accepted ? EmailType.NotaryApproved : EmailType.NotaryRejected;

        try
        {
            await _emailService.SendEmailAsync(email, new EmailMessage(template)
            {
                FirstName = prenom,
                Name = entiteNom,
                Reason = decision.Motif
            });
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Échec de l'envoi de l'e-mail de décision : {Erreur}", exception.GetType().Name);
        }
    }
}
