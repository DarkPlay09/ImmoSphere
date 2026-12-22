using ImmoSphere.Domain.Core.Financement;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Infrastructure.Financement;

public sealed class FournisseurTauxBce(
    HttpClient httpClient)
    : IFournisseurTauxHypothecaireReference
{
    private const string Endpoint =
        "service/data/MIR/M.BE.B.A2C.P.R.A.2250.EUR.N" +
        "?lastNObservations=1&format=csvdata";

    public async Task<TauxHypothecaireReference> ObtenirDernierTauxAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(
            Endpoint,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var contenu = await response.Content.ReadAsStringAsync(
            cancellationToken);

        return LecteurTauxBceCsv.Lire(
            contenu,
            DateTimeOffset.UtcNow);
    }
}