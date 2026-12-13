using System.Net;
using System.Text;
using ImmoSphere.Infrastructure.Financement;

namespace ImmoSphere.Infrastructure.Tests.Financement;

[TestClass]
public sealed class FournisseurTauxBceTest
{
    private const string Serie =
        "MIR.M.BE.B.A2C.P.R.A.2250.EUR.N";

    [TestMethod]
    public async Task RecupereLeDernierTauxDisponible()
    {
        var csv = $"""
            KEY,TIME_PERIOD,OBS_VALUE
            {Serie},2026-10,3.67
            """;

        using var handler = new FauxHandlerHttp(
            HttpStatusCode.OK,
            csv);

        using var client = CreerClient(handler);

        var fournisseur = new FournisseurTauxBce(client);

        var resultat = await fournisseur.ObtenirDernierTauxAsync();

        Assert.AreEqual(3.67m, resultat.TauxAnnuelPourcent);

        Assert.AreEqual(
            new DateOnly(2026, 10, 1),
            resultat.MoisReference);

        Assert.IsNotNull(handler.UrlRequete);

        Assert.AreEqual(
            "https://data-api.ecb.europa.eu/service/data/MIR/" +
            "M.BE.B.A2C.P.R.A.2250.EUR.N" +
            "?lastNObservations=1&format=csvdata",
            handler.UrlRequete.AbsoluteUri);
    }

    [TestMethod]
    public async Task SignaleUneIndisponibiliteDeLaBce()
    {
        using var handler = new FauxHandlerHttp(
            HttpStatusCode.ServiceUnavailable,
            string.Empty);

        using var client = CreerClient(handler);

        var fournisseur = new FournisseurTauxBce(client);

        await Assert.ThrowsExactlyAsync<HttpRequestException>(
            () => fournisseur.ObtenirDernierTauxAsync());
    }

    [TestMethod]
    public async Task RefuseUneReponseInvalide()
    {
        using var handler = new FauxHandlerHttp(
            HttpStatusCode.OK,
            "Réponse invalide");

        using var client = CreerClient(handler);

        var fournisseur = new FournisseurTauxBce(client);

        await Assert.ThrowsExactlyAsync<InvalidDataException>(
            () => fournisseur.ObtenirDernierTauxAsync());
    }

    private static HttpClient CreerClient(
        HttpMessageHandler handler)
    {
        return new HttpClient(handler)
        {
            BaseAddress = new Uri(
                "https://data-api.ecb.europa.eu/")
        };
    }

    private sealed class FauxHandlerHttp(
        HttpStatusCode statut,
        string contenu) : HttpMessageHandler
    {
        public Uri? UrlRequete { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            UrlRequete = request.RequestUri;

            var response = new HttpResponseMessage(statut)
            {
                Content = new StringContent(
                    contenu,
                    Encoding.UTF8,
                    "text/csv")
            };

            return Task.FromResult(response);
        }
    }
}