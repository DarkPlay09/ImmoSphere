using System.Globalization;
using System.Net;
using ImmoSphere.Infrastructure.Persistence.Entities;

namespace ImmoSphere.Infrastructure.Repositories;

public partial class RendezVousRepository
{
    private static readonly TimeZoneInfo FuseauBelgique =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels");

    private static string FormaterDateNotification(DateTime dateUtc)
    {
        var dateLocale = TimeZoneInfo.ConvertTimeFromUtc(
            dateUtc,
            FuseauBelgique);

        return dateLocale.ToString(
            "dddd d MMMM yyyy 'à' HH:mm",
            CultureInfo.GetCultureInfo("fr-BE"));
    }

    private void AjouterNotificationRendezVous(
        int rendezVousId,
        int? destinataireId,
        string? titreBien,
        string sujet,
        string message,
        DateTime maintenantUtc)
    {
        var titre = WebUtility.HtmlEncode(
            titreBien ?? "Bien immobilier");

        var contenu = WebUtility.HtmlEncode(message)
            .Replace("\n", "<br>");

        var body = $"""
            <!DOCTYPE html>
            <html lang="fr">
            <head>
                <meta charset="UTF-8">
            </head>
            <body style="margin:0;padding:24px;background:#f5f2f9;font-family:Arial,sans-serif;color:#1b1b20;">
                <div style="max-width:560px;margin:auto;background:#ffffff;border-radius:12px;overflow:hidden;">
                    <div style="background:#521453;padding:24px;color:#ffffff;">
                        <h1 style="margin:0;font-size:24px;">ImmoSphere</h1>
                        <p style="margin:8px 0 0;font-size:13px;">
                            Gestion de vos rendez-vous
                        </p>
                    </div>
                    <div style="padding:24px;">
                        <h2 style="margin:0 0 16px;font-size:20px;">
                            {WebUtility.HtmlEncode(sujet)}
                        </h2>
                        <p>Bonjour,</p>
                        <div style="background:#f5f2f9;border-radius:8px;padding:16px;margin:20px 0;">
                            <strong>{titre}</strong>
                            <p style="font-size:13px;margin:8px 0 0;">
                                Rendez-vous n°{rendezVousId}
                            </p>
                        </div>
                        <p style="line-height:1.7;font-size:14px;">
                            {contenu}
                        </p>
                        <p style="line-height:1.7;font-size:14px;">
                            Consultez votre espace Mes rendez-vous pour connaître
                            l'état actuel de votre visite.
                        </p>
                        <p>À bientôt,<br>L'équipe ImmoSphere</p>
                    </div>
                    <div style="padding:20px;background:#f5f2f9;text-align:center;color:#655a64;font-size:12px;">
                        Cet e-mail a été envoyé automatiquement.
                    </div>
                </div>
            </body>
            </html>
            """;

        _context.NotificationsRendezVous.Add(
            new NotificationRendezVousEntity
            {
                RendezVousId = rendezVousId,
                DestinataireId = destinataireId,
                Sujet = $"ImmoSphere - {sujet}",
                Contenu = body,
                CreeLeUtc = maintenantUtc,
                ProchaineTentativeUtc = maintenantUtc,
                Tentatives = 0
            });
    }
}