using System.Net;
using System.Text;
using System.Text.Json;
using ImmoSphere.Infrastructure.Connectivity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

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
    private const string AdresseOfficielle = """
        {"id":"geodata.wallonie.be/id/Address/123/1","status":"current","houseNumber":"10",
        "hasStreetName":{"name":{"fr":"Rue du Trou du Sart"}},
        "hasMunicipality":{"name":{"fr":"Fernelmont"}},
        "hasPostalInfo":{"postCode":"5380","name":{"fr":"Fernelmont"}},
        "hasPartOfMunicipality":{"name":{"fr":"Bierwart"}},
        "addressPosition":{"wgs84":{"lat":50.53674370062747,"long":4.96914489035885}}}
        """;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task SuggestionsClassentLesPrefixesSansAccentsEtConserventLesRuesHomonymes()
    {
        using var handler = new BestAddressHandler(uri =>
        {
            Assert.AreEqual(Endpoint + "streets", uri.GetLeftPart(UriPartial.Path));
            var query = QueryHelpers.ParseQuery(uri.Query);
            Assert.AreEqual("5380", query["postCode"].ToString());
            Assert.AreEqual("current", query["status"].ToString());
            Assert.IsFalse(query.ContainsKey("streetName"));

            return (query["page"].ToString() == "1" ? """
                {"items":[{"id":"rue-1","status":"current","name":{"fr":"Rue des Écoles"},
                "isAssignedBy":{"name":{"fr":"Fernelmont"}}}],"next":"streets?page=2"}
                """ : """
                {"items":[{"id":"rue-2","status":"current","name":{"fr":"Écoles"}},
                {"id":"rue-3","status":"current","name":{"fr":"Rue des Écoles"},
                "isAssignedBy":{"name":{"fr":"Autre commune"}}},
                {"id":"rue-1","status":"current","name":{"fr":"Rue des Écoles"}},
                {"id":"rue-4","status":"retired","name":{"fr":"Écoles anciennes"}}]}
                """, HttpStatusCode.OK);
        });
        using var http = CreateHttpClient(handler);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var geocodeur = new BestAddressGeocoder(http, cache);

        var suggestions = await geocodeur.SuggererRuesAsync("5380", "ecoles");
        Assert.IsNotNull(suggestions);
        CollectionAssert.AreEqual(new[] { "rue-2", "rue-1", "rue-3" },
            suggestions.Select(rue => rue.IdentifiantRueBest).ToArray());
        Assert.AreEqual("Fernelmont", suggestions[1].Commune);
        Assert.AreEqual("Namur", suggestions[1].Province);
        Assert.AreEqual("Autre commune", suggestions[2].Commune);

        var nouvelleSaisie = await new BestAddressGeocoder(http, cache).SuggererRuesAsync("5380", "Rue");
        Assert.IsNotNull(nouvelleSaisie);
        Assert.HasCount(2, nouvelleSaisie);
        CollectionAssert.AreEqual(new[] { "1", "2" }, handler.Requetes.Select(uri =>
            QueryHelpers.ParseQuery(uri.Query)["page"].ToString()).ToArray());
    }

    [TestMethod]
    public async Task SuggestionsLimitentLaReponseAHuitRues()
    {
        string rues = string.Join(",", Enumerable.Range(1, 10).Select(numero =>
            $$$"""{"id":"rue-{{{numero}}}","status":"current","name":{"fr":"Rue des Écoles {{{numero}}}"}}"""));
        using var handler = new BestAddressHandler(ResponseWith(rues));
        using var http = CreateHttpClient(handler);

        var suggestions = await new BestAddressGeocoder(http).SuggererRuesAsync("5380", "ecoles");

        Assert.IsNotNull(suggestions);
        Assert.HasCount(8, suggestions);
    }

    [TestMethod]
    public async Task ConfirmeLesChampsOfficielsEtLesCoordonnees()
    {
        using var handler = new BestAddressHandler(ResponseWith(AdresseOfficielle));
        using var http = CreateHttpClient(handler);

        var resultat = await ConfirmerAsync(http);

        Assert.AreEqual(StatutConfirmationAdresse.Confirmee, resultat.Statut);
        Assert.AreEqual(new AdresseBelgeBest("geodata.wallonie.be/id/Address/123/1", "Rue du Trou du Sart",
            "10", null, "5380", "Bierwart", "Fernelmont", new BuildingCoordinates(50.53674370062747, 4.96914489035885)),
            resultat.AdresseConfirmee);
        Assert.AreEqual("Namur", resultat.AdresseConfirmee?.Province);
        Assert.IsFalse(QueryHelpers.ParseQuery(handler.RequestUri!.Query).ContainsKey("firstOfBuilding"));
    }

    [TestMethod]
    public async Task RetourneLesBoitesAmbiguesSansConfirmerUneAdresse()
    {
        string autreAdresse = AdresseOfficielle.Replace("/123/1", "/456/1", StringComparison.Ordinal)
            .Replace("\"houseNumber\":\"10\"", "\"houseNumber\":\"10\",\"boxNumber\":\"2A\"", StringComparison.Ordinal);
        using var handler = new BestAddressHandler(ResponseWith(AdresseOfficielle + "," + autreAdresse));
        using var http = CreateHttpClient(handler);

        var resultat = await ConfirmerAsync(http);

        Assert.AreEqual(StatutConfirmationAdresse.Ambigue, resultat.Statut);
        Assert.IsNull(resultat.AdresseConfirmee);
        CollectionAssert.AreEqual(new string?[] { null, "2A" }, resultat.Correspondances.Select(a => a.Boite).ToArray());
    }

    [TestMethod]
    public async Task DistingueAdresseAbsenteServiceIndisponibleEtCoordonneesManquantes()
    {
        using var vide = new BestAddressHandler(ResponseWith(""));
        using var panne = new BestAddressHandler("", HttpStatusCode.ServiceUnavailable);
        using var sansCoordonnees = new BestAddressHandler(ResponseWith(AdresseOfficielle.Replace(
            "50.53674370062747", "null", StringComparison.Ordinal)));
        using var httpVide = CreateHttpClient(vide);
        using var httpPanne = CreateHttpClient(panne);
        using var httpSansCoordonnees = CreateHttpClient(sansCoordonnees);

        Assert.AreEqual(StatutConfirmationAdresse.Introuvable, (await ConfirmerAsync(httpVide)).Statut);
        Assert.AreEqual(StatutConfirmationAdresse.ServiceIndisponible, (await ConfirmerAsync(httpPanne)).Statut);
        var resultat = await ConfirmerAsync(httpSansCoordonnees);
        Assert.AreEqual(StatutConfirmationAdresse.CoordonneesIndisponibles, resultat.Statut);
        Assert.IsNull(resultat.AdresseConfirmee);
        Assert.AreEqual("geodata.wallonie.be/id/Address/123/1", resultat.Correspondances.Single().IdentifiantBest);
    }

    [TestMethod]
    public async Task UnePageSupplementaireEmpecheLaConfirmationAutomatique()
    {
        using var handler = new BestAddressHandler($$"""{"items":[{{AdresseOfficielle}}],"next":"addresses?page=2"}""");
        using var http = CreateHttpClient(handler);

        var resultat = await ConfirmerAsync(http);

        Assert.AreEqual(StatutConfirmationAdresse.Ambigue, resultat.Statut);
        Assert.IsNull(resultat.AdresseConfirmee);
    }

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

    private Task<ResultatConfirmationAdresse> ConfirmerAsync(HttpClient http) =>
        new BestAddressGeocoder(http).ConfirmerAdresseAsync("Rue du Trou du Sart", "10", "5380",
            cancellationToken: TestContext.CancellationTokenSource.Token);

    private Task<BuildingCoordinates?> GeocodeAsync(
        HttpClient http, string? numero = "10", string codePostal = "5380", string? boite = null) =>
        new BestAddressGeocoder(http).GeocodeAsync(
            "Rue du Trou du Sart", numero, codePostal, boite, TestContext.CancellationTokenSource.Token);

    private static string ResponseWith(string addresses) => $$"""{"items":[{{addresses}}]}""";

    private static HttpClient CreateHttpClient(HttpMessageHandler handler) =>
        new(handler, disposeHandler: false) { BaseAddress = new Uri(Endpoint) };

    private sealed class BestAddressHandler(Func<Uri, (string Body, HttpStatusCode Statut)> repondre) : HttpMessageHandler
    {
        public BestAddressHandler(string body, HttpStatusCode status = HttpStatusCode.OK) : this(_ => (body, status)) { }

        public List<Uri> Requetes { get; } = [];
        public Uri? RequestUri => Requetes.LastOrDefault();

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.AreEqual(HttpMethod.Get, request.Method);
            Assert.AreEqual("application/json", request.Headers.Accept.Single().MediaType);
            Assert.IsNull(request.Content);
            var uri = request.RequestUri!;
            Requetes.Add(uri);
            var (body, status) = repondre(uri);
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
