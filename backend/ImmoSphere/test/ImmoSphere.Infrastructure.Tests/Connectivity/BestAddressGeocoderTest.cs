using System.Net;
using System.Text;
using System.Text.Json;
using ImmoSphere.Infrastructure.Connectivity;
using Microsoft.AspNetCore.WebUtilities;

namespace ImmoSphere.Infrastructure.Tests.Connectivity;

[TestClass]
public sealed class BestAddressGeocoderTest
{
    private const string Endpoint = "https://best.pr.fedservices.be/api/opendata/best/v1/belgianAddress/v2/";
    private const string Fernelmont = """
        {"status":"current","houseNumber":"10","hasPostalInfo":{"postCode":"5380"},
        "addressPosition":{"wgs84":{"lat":50.53674370062747,"long":4.96914489035885}}}
        """;
    private const string AdresseAvecBoite = """
        {"status":"current","houseNumber":"10","boxNumber":"2A","hasPostalInfo":{"postCode":"5380"},
        "addressPosition":{"wgs84":{"lat":50.53674370062747,"long":4.96914489035885}}}
        """;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task RetourneLesCoordonneesWgs84DuBatiment()
    {
        using var handler = new BestAddressHandler(ResponseWith(Fernelmont));
        using HttpClient http = CreateHttpClient(handler);

        BuildingCoordinates? coordinates = await GeocodeAsync(http);

        Assert.AreEqual(new BuildingCoordinates(50.53674370062747, 4.96914489035885), coordinates);
        Uri uri = handler.RequestUri!;
        Assert.AreEqual(Endpoint + "addresses", uri.GetLeftPart(UriPartial.Path));
        var parameters = QueryHelpers.ParseQuery(uri.Query);
        Assert.AreEqual("Rue du Trou du Sart", parameters["streetName"].ToString());
        Assert.AreEqual("10", parameters["houseNumber"].ToString());
        Assert.AreEqual("5380", parameters["postCode"].ToString());
        Assert.AreEqual("current", parameters["status"].ToString());
        Assert.AreEqual("true", parameters["firstOfBuilding"].ToString());
        Assert.IsFalse(parameters.ContainsKey("boxNumber"));
    }

    [TestMethod]
    public async Task RechercheLaBoiteLorsquelleEstRenseignee()
    {
        using var handler = new BestAddressHandler(ResponseWith(AdresseAvecBoite));
        using HttpClient http = CreateHttpClient(handler);

        Assert.IsNotNull(await GeocodeAsync(http, boite: "2A"));
        var parameters = QueryHelpers.ParseQuery(handler.RequestUri!.Query);
        Assert.AreEqual("2A", parameters["boxNumber"].ToString());
        Assert.IsFalse(parameters.ContainsKey("firstOfBuilding"));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("""{"status":"current","houseNumber":"10","hasPostalInfo":{"postCode":"5380"}}""")]
    [DataRow("""{"status":"current","houseNumber":"10","hasPostalInfo":{"postCode":"5380"},"addressPosition":{"wgs84":{"lat":91,"long":4.969}}}""")]
    [DataRow(Fernelmont + "," + AdresseAvecBoite)]
    public async Task NeRetournePasDePointAbsentInvalideOuAmbigu(string addresses)
    {
        using var handler = new BestAddressHandler(ResponseWith(addresses));
        using HttpClient http = CreateHttpClient(handler);

        Assert.IsNull(await GeocodeAsync(http));
    }

    [TestMethod]
    public async Task RefuseUneRechercheDePlusieursPages()
    {
        using var handler = new BestAddressHandler($$"""{"items":[{{Fernelmont}}],"next":"addresses?page=2"}""");
        using HttpClient http = CreateHttpClient(handler);

        Assert.IsNull(await GeocodeAsync(http));
    }

    [TestMethod]
    public async Task RefuseUneAdresseDontLeCodePostalDiffere()
    {
        using var handler = new BestAddressHandler(ResponseWith(Fernelmont));
        using HttpClient http = CreateHttpClient(handler);

        Assert.IsNull(await GeocodeAsync(http, codePostal: "5000"));
    }

    [TestMethod]
    public async Task RefuseUneAdresseDontLaBoiteDiffere()
    {
        using var handler = new BestAddressHandler(ResponseWith(AdresseAvecBoite));
        using HttpClient http = CreateHttpClient(handler);

        Assert.IsNull(await GeocodeAsync(http, boite: "2B"));
    }

    [TestMethod]
    public async Task NeContactePasBestAddressSiLAdresseEstIncomplete()
    {
        using var handler = new BestAddressHandler(ResponseWith(Fernelmont));
        using HttpClient http = CreateHttpClient(handler);

        Assert.IsNull(await GeocodeAsync(http, numero: null));
        Assert.IsNull(handler.RequestUri);
    }

    [TestMethod]
    public async Task DistingueUnePanneDuneAdresseIntrouvable()
    {
        using var handler = new BestAddressHandler("", HttpStatusCode.ServiceUnavailable);
        using HttpClient http = CreateHttpClient(handler);

        HttpRequestException error = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => GeocodeAsync(http));

        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, error.StatusCode);
    }

    [TestMethod]
    public async Task DistingueUneReponseInattendueDuneListeVide()
    {
        using var handler = new BestAddressHandler("""{"message":"Erreur BeSt Address"}""");
        using HttpClient http = CreateHttpClient(handler);

        await Assert.ThrowsExactlyAsync<JsonException>(() => GeocodeAsync(http));
    }

    private Task<BuildingCoordinates?> GeocodeAsync(
        HttpClient http, string? numero = "10", string codePostal = "5380", string? boite = null) =>
        new BestAddressGeocoder(http).GeocodeAsync(
            "Rue du Trou du Sart", numero, codePostal, boite, TestContext.CancellationTokenSource.Token);

    private static string ResponseWith(string addresses) => $$"""{"items":[{{addresses}}]}""";

    private static HttpClient CreateHttpClient(HttpMessageHandler handler) =>
        new(handler, disposeHandler: false) { BaseAddress = new Uri(Endpoint) };

    private sealed class BestAddressHandler(string body, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.AreEqual(HttpMethod.Get, request.Method);
            Assert.AreEqual("application/json", request.Headers.Accept.Single().MediaType);
            Assert.IsNull(request.Content);
            RequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
