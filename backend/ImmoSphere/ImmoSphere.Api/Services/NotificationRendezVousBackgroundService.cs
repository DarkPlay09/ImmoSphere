using ImmoSphere.Infrastructure.Services.Email;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Api.Services;

public sealed class NotificationRendezVousBackgroundService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<NotificationRendezVousBackgroundService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                for (var i = 0; i < 20; i++)
                {
                    if (stoppingToken.IsCancellationRequested)
                    {
                        return;
                    }

                    if (!await TraiterNotificationAsync(stoppingToken))
                    {
                        break;
                    }
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Erreur du service de notifications de rendez-vous.");
            }

            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(10),
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    private async Task<bool> TraiterNotificationAsync(
        CancellationToken cancellationToken)
    {
        await using var scope =
            scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var emailService = scope.ServiceProvider
            .GetRequiredService<IEmailTransport>();

        var maintenantUtc =
            timeProvider.GetUtcNow().UtcDateTime;

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                cancellationToken);

        var notifications = await db.NotificationsRendezVous
            .FromSqlInterpolated(
                $"""
                 SELECT *
                 FROM notification_rendez_vous
                 WHERE envoye_le_utc IS NULL
                   AND prochaine_tentative_utc <= {maintenantUtc}
                 ORDER BY prochaine_tentative_utc, id_notification
                 LIMIT 1
                 FOR UPDATE SKIP LOCKED
                 """)
            .ToListAsync(cancellationToken);

        var notification = notifications.SingleOrDefault();

        if (notification is null)
        {
            return false;
        }

        notification.Tentatives++;

        try
        {
            var recipient = await db.Utilisateurs
                .AsNoTracking()
                .Where(u =>
                    u.Id == notification.DestinataireId
                    && u.IdentityUser.EmailConfirmed)
                .Select(u => new { u.IdentityUser.Email, u.LanguePreferee })
                .SingleOrDefaultAsync(cancellationToken);

            if (recipient == null || string.IsNullOrWhiteSpace(recipient.Email))
            {
                throw new InvalidOperationException(
                    "Adresse e-mail du destinataire indisponible.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            var email = AppointmentEmailQueue.Render(notification, recipient.LanguePreferee);
            await emailService.SendAsync(recipient.Email, email);

            notification.EnvoyeLeUtc =
                timeProvider.GetUtcNow().UtcDateTime;

            notification.DerniereErreur = null;

            logger.LogInformation(
                "Notification {NotificationId} envoyée.",
                notification.Id);
        }
        catch (Exception exception)
            when (!cancellationToken.IsCancellationRequested)
        {
            var delaiMinutes = Math.Min(
                60,
                Math.Pow(
                    2,
                    Math.Min(notification.Tentatives - 1, 6)));

            notification.ProchaineTentativeUtc =
                timeProvider.GetUtcNow().UtcDateTime
                    .AddMinutes(delaiMinutes);

            notification.DerniereErreur =
                exception.GetType().Name;

            logger.LogWarning(
                "Échec de la notification {NotificationId}. "
                + "Tentative {Tentative}. "
                + "Prochain essai dans {Delai} minutes. "
                + "Erreur : {Erreur}.",
                notification.Id,
                notification.Tentatives,
                delaiMinutes,
                notification.DerniereErreur);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }
}