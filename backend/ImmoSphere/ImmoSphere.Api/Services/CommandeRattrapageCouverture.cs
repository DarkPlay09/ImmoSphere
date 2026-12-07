using ImmoSphere.Infrastructure;
using ImmoSphere.Infrastructure.Connectivity;

namespace ImmoSphere.Api.Services;

internal static class CommandeRattrapageCouverture
{
    public const string Nom = "--rattraper-couverture-internet";
    // sudo docker compose exec -T api dotnet ImmoSphere.Api.dll --rattraper-couverture-internet --limit 5
    // dotnet run --project backend/ImmoSphere/ImmoSphere.Api -- --rattraper-couverture-internet --limit 5
    public static async Task<int> ExecuterAsync(WebApplicationBuilder builder, string[] arguments)
    {
        bool appliquer = false;
        int limite = 20;
        int apresId = 0;
        for (int i = 0; i < arguments.Length; i++)
        {
            switch (arguments[i])
            {
                case "--apply":
                    appliquer = true;
                    break;
                case "--limit" when i + 1 < arguments.Length
                    && int.TryParse(arguments[i + 1], out int nombre) && nombre is >= 1 and <= 100:
                    limite = nombre;
                    i++;
                    break;
                case "--after-id" when i + 1 < arguments.Length
                    && int.TryParse(arguments[i + 1], out int identifiant) && identifiant >= 0:
                    apresId = identifiant;
                    i++;
                    break;
                default:
                    Console.Error.WriteLine($"Usage : {Nom} [--apply] [--limit 1-100] [--after-id ID]");
                    return 2;
            }
        }

        builder.Services.AddPersistence(builder.Configuration).AddCouvertureInternet();
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        using var annulation = new CancellationTokenSource();
        void Annuler(object? sender, ConsoleCancelEventArgs evenement)
        {
            evenement.Cancel = true;
            annulation.Cancel();
        }

        Console.CancelKeyPress += Annuler;
        try
        {
            var rattrapage = scope.ServiceProvider.GetRequiredService<RattrapageCouvertureInternet>();
            return await rattrapage.ExecuterAsync(appliquer, limite, apresId, Console.Out, annulation.Token);
        }
        catch (OperationCanceledException) when (annulation.IsCancellationRequested)
        {
            Console.Error.WriteLine("Rattrapage interrompu. Les vérifications enregistrées sont conservées.");
            return 130;
        }
        finally
        {
            Console.CancelKeyPress -= Annuler;
        }
    }
}
