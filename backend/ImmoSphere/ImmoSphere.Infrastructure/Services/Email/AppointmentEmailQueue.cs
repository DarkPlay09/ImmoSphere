using System.Text.Json;
using System.Text.Json.Serialization;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Persistence.Entities;

namespace ImmoSphere.Infrastructure.Services.Email;

public static class AppointmentEmailQueue
{
    // Les anciennes notifications contiennent déjà leur sujet et leur HTML en français.
    private const string Prefix = "ImmoSphere:visit:v1:";
    private static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static NotificationRendezVousEntity Create(
        int? recipientId, EmailType type, VisitDetails visit, DateTime nowUtc, string? reason = null)
    {
        return new NotificationRendezVousEntity
        {
            RendezVousId = visit.Id,
            DestinataireId = recipientId,
            Sujet = Prefix + type,
            Contenu = JsonSerializer.Serialize(new VisitPayload(visit, reason), Options),
            CreeLeUtc = nowUtc,
            ProchaineTentativeUtc = nowUtc
        };
    }

    // Conserver les horaires de l'événement, mais choisir la langue au moment de l'envoi.
    public static RenderedEmail Render(NotificationRendezVousEntity notification, string language)
    {
        if (!notification.Sujet.StartsWith(Prefix, StringComparison.Ordinal))
            return new RenderedEmail(notification.Sujet, notification.Contenu, "fr");

        var type = Enum.Parse<EmailType>(notification.Sujet[Prefix.Length..]);
        var payload = JsonSerializer.Deserialize<VisitPayload>(notification.Contenu, Options)
            ?? throw new InvalidOperationException("Notification de rendez-vous vide.");

        return EmailCatalog.Render(new EmailMessage(type)
        {
            Visit = payload.Visit,
            Reason = payload.Reason
        }, language);
    }

    private record VisitPayload(VisitDetails Visit, string? Reason);
}
