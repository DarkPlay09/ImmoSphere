using ImmoSphere.Domain.Repository;

namespace ImmoSphere.Api.Services;

public sealed class ExpirationModificationsRendezVousService
    : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly ILogger<ExpirationModificationsRendezVousService>
        _logger;

    public ExpirationModificationsRendezVousService(
        IServiceScopeFactory scopeFactory,
        ILogger<ExpirationModificationsRendezVousService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromMinutes(1));

        try
        {
            do
            {
                try
                {
                    await using var scope =
                        _scopeFactory.CreateAsyncScope();

                    var repository = scope.ServiceProvider
                        .GetRequiredService<IRendezVousRepository>();

                    var echecs =
                        await repository.ExpirerModificationsAsync(
                            stoppingToken);

                    if (echecs.Count > 0)
                    {
                        _logger.LogWarning(
                            "Demandes dont l'expiration a échoué : {Ids}",
                            string.Join(", ", echecs));
                    }
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "Erreur lors de l'expiration des demandes de modification.");
                }
            }
            while (await timer.WaitForNextTickAsync(
                stoppingToken));
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}