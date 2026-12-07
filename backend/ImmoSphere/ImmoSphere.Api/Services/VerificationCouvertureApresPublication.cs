using System.Threading.Channels;
using ImmoSphere.Infrastructure.Connectivity;

namespace ImmoSphere.Api.Services;

public sealed class VerificationCouvertureApresPublication(
    IServiceScopeFactory scopeFactory, ILogger<VerificationCouvertureApresPublication> logger) : BackgroundService
{
    private readonly Channel<int> _annonces = Channel.CreateBounded<int>(new BoundedChannelOptions(100)
    {
        SingleReader = true
    });

    public void Planifier(int id)
    {
        if (!_annonces.Writer.TryWrite(id))
        {
            logger.LogWarning("File de vérification Internet pleine. Le bien {BienId} reste à vérifier.", id);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (int id in _annonces.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var rattrapage = scope.ServiceProvider.GetRequiredService<RattrapageCouvertureInternet>();
                string resultat = await rattrapage.CompleterBienPublieAsync(id, stoppingToken);
                logger.LogInformation("Vérification Internet du bien {BienId}. {Resultat}", id, resultat);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "La couverture Internet du bien {BienId} reste à vérifier.", id);
            }
        }
    }
}
