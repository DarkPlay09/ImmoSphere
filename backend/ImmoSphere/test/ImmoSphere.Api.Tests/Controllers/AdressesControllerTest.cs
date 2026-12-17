using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text;
using System.Text.Json;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.Adresses;
using ImmoSphere.Infrastructure.Connectivity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class AdressesControllerTest
{
    private const string IdentifiantBest = "geodata.wallonie.be/id/Address/123/1";
    private const string IdentifiantRue = "https://data.vlaanderen.be/id/straatnaam/616/2023-11-01T08:19:53+01:00";
    private const string AdresseBest = """
        {"id":"geodata.wallonie.be/id/Address/123/1","status":"current","houseNumber":"10",
         "hasStreetName":{"name":{"fr":"Rue du Trou du Sart"}},
         "hasMunicipality":{"name":{"fr":"Fernelmont"}},
         "hasPostalInfo":{"postCode":"5380","name":{"fr":"Fernelmont"}},
         "addressPosition":{"wgs84":{"lat":50.53674,"long":4.96914}}}
        """;

    [TestMethod]
    [DataRow("Trou", HttpStatusCode.OK, StatusCodes.Status200OK, 1)]
    [DataRow("Autre", HttpStatusCode.OK, StatusCodes.Status200OK, 0)]
    [DataRow("Trou", HttpStatusCode.ServiceUnavailable, StatusCodes.Status503ServiceUnavailable, 0)]
    [DataRow(" T ", HttpStatusCode.OK, StatusCodes.Status400BadRequest, 0)]
    public async Task SuggestionsRetournentUneListeOuUnCodeErreur(
        string texte, HttpStatusCode statutBest, int statutAttendu, int nombreAttendu)
    {
        using var handler = new BestAddressHandler("""
            {"items":[{"id":"rue-1","status":"current","name":{"fr":"Rue du Trou du Sart"},
            "isAssignedBy":{"name":{"fr":"Fernelmont"}}}]}
            """, statutBest);
        using var client = new HttpClient(handler, disposeHandler: false) { BaseAddress = new Uri("https://best.example/") };
        var controller = new AdressesController(new BestAddressGeocoder(client));

        var resultat = (ObjectResult)await controller.SuggererAsync(new SuggestionsRuesQueryDto
        {
            CodePostal = "5380", Rue = texte
        }, CancellationToken.None);

        Assert.AreEqual(statutAttendu, resultat.StatusCode);
        if (statutAttendu == StatusCodes.Status200OK)
            Assert.AreEqual(nombreAttendu, LireCorps(resultat).GetArrayLength());
        else if (statutAttendu == StatusCodes.Status503ServiceUnavailable)
            Assert.AreEqual("service_adresses_indisponible", LireCorps(resultat).GetProperty("code").GetString());
        else
            Assert.IsNull(handler.Requete);
    }

    [TestMethod]
    public async Task RetourneLAdresseOfficielleEtLesCoordonnees()
    {
        using var handler = new BestAddressHandler(ReponseBest(AdresseBest));
        var resultat = await ConfirmerAsync(handler);

        Assert.AreEqual(StatusCodes.Status200OK, resultat.StatusCode);
        Assert.AreEqual(new AdresseBelgeBest("geodata.wallonie.be/id/Address/123/1", "Rue du Trou du Sart",
            "10", null, "5380", "Fernelmont", "Fernelmont", new BuildingCoordinates(50.53674, 4.96914)),
            resultat.Value);
        var query = QueryHelpers.ParseQuery(handler.Requete!.Query);
        Assert.AreEqual("Rue du Trou du Sart", query["streetName"].ToString());
        Assert.AreEqual("10", query["houseNumber"].ToString());
        Assert.AreEqual("5380", query["postCode"].ToString());
        Assert.IsFalse(query.ContainsKey("streetId"));
        Assert.AreEqual("wallonia", LireCorps(resultat).GetProperty("region").GetString());
        Assert.AreEqual("Namur", LireCorps(resultat).GetProperty("province").GetString());
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("Une rue saisie précédemment")]
    public async Task ConfirmeDansLaRueChoisieMemeEnPresenceDUneRueHomonyme(string? rue)
    {
        string adresseChoisie = AdresseAvecRue(IdentifiantRue);
        string adresseHomonyme = AdresseAvecRue("rue-homonyme");
        using var handler = new BestAddressHandler(ReponseBest(adresseHomonyme + "," + adresseChoisie));

        var resultat = await ConfirmerAsync(handler, IdentifiantRue, rue);

        Assert.AreEqual(StatusCodes.Status200OK, resultat.StatusCode);
        Assert.AreEqual(IdentifiantBest, LireCorps(resultat).GetProperty("identifiantBest").GetString());
        var requete = handler.Requete!;
        var query = QueryHelpers.ParseQuery(requete.Query);
        Assert.AreEqual(IdentifiantRue, query["streetId"].ToString());
        Assert.IsFalse(query.ContainsKey("streetName"));
        Assert.AreEqual("10", query["houseNumber"].ToString());
        Assert.AreEqual("5380", query["postCode"].ToString());
    }

    [TestMethod]
    public async Task NeConfirmePasUneAdresseDuneAutreRue()
    {
        using var handler = new BestAddressHandler(ReponseBest(AdresseAvecRue("rue-homonyme")));

        var resultat = await ConfirmerAsync(handler, IdentifiantRue);

        Assert.AreEqual(StatusCodes.Status422UnprocessableEntity, resultat.StatusCode);
        Assert.AreEqual("adresse_introuvable", LireCorps(resultat).GetProperty("code").GetString());
    }

    [TestMethod]
    [DataRow(null, null, false)]
    [DataRow("Rue du Trou du Sart", null, true)]
    [DataRow(null, IdentifiantRue, true)]
    public void LaValidationExigeUnNomOuUnIdentifiantDeRue(string? rue, string? identifiant, bool valide)
    {
        var demande = new ConfirmerAdresseRequestDto
        {
            Rue = rue, IdentifiantRueBest = identifiant, Numero = "10", CodePostal = "5380"
        };

        Assert.AreEqual(valide, Validator.TryValidateObject(demande, new ValidationContext(demande), [], true));
    }

    [TestMethod]
    public async Task RetourneLesDeuxCorrespondancesEnCasDAmbiguite()
    {
        string autreAdresse = AdresseBest.Replace("/123/1", "/456/1", StringComparison.Ordinal)
            .Replace("\"houseNumber\":\"10\"", "\"houseNumber\":\"10\",\"boxNumber\":\"2A\"", StringComparison.Ordinal);
        using var handler = new BestAddressHandler(ReponseBest(AdresseBest + "," + autreAdresse));
        var resultat = await ConfirmerAsync(handler);

        Assert.AreEqual(StatusCodes.Status409Conflict, resultat.StatusCode);
        var body = LireCorps(resultat);
        Assert.AreEqual("adresse_ambigue", body.GetProperty("code").GetString());
        var correspondances = body.GetProperty("correspondances");
        CollectionAssert.AreEqual(new[] { "geodata.wallonie.be/id/Address/123/1", "geodata.wallonie.be/id/Address/456/1" },
            correspondances.EnumerateArray().Select(adresse => adresse.GetProperty("identifiantBest").GetString()).ToArray());
        Assert.AreEqual("2A", correspondances[1].GetProperty("boite").GetString());
    }

    [TestMethod]
    public async Task RetourneUneAdresseIntrouvableQuandLaListeBestEstVide()
    {
        using var handler = new BestAddressHandler(ReponseBest(""));
        var resultat = await ConfirmerAsync(handler);

        Assert.AreEqual(StatusCodes.Status422UnprocessableEntity, resultat.StatusCode);
        Assert.AreEqual("adresse_introuvable", LireCorps(resultat).GetProperty("code").GetString());
    }

    [TestMethod]
    public async Task RetourneLAdresseMemeSiLesCoordonneesSontIndisponibles()
    {
        string adresseSansCoordonnees = AdresseBest.Replace("50.53674", "null", StringComparison.Ordinal);
        using var handler = new BestAddressHandler(ReponseBest(adresseSansCoordonnees));
        var resultat = await ConfirmerAsync(handler);

        Assert.AreEqual(StatusCodes.Status422UnprocessableEntity, resultat.StatusCode);
        var body = LireCorps(resultat);
        Assert.AreEqual("coordonnees_indisponibles", body.GetProperty("code").GetString());
        var adresse = body.GetProperty("correspondances").EnumerateArray().Single();
        Assert.AreEqual("geodata.wallonie.be/id/Address/123/1", adresse.GetProperty("identifiantBest").GetString());
        Assert.AreEqual(JsonValueKind.Null, adresse.GetProperty("coordonnees").ValueKind);
    }

    [TestMethod]
    public async Task RetourneUneIndisponibiliteQuandBestEstEnPanne()
    {
        using var handler = new BestAddressHandler("{}", HttpStatusCode.ServiceUnavailable);
        var resultat = await ConfirmerAsync(handler);

        Assert.AreEqual(StatusCodes.Status503ServiceUnavailable, resultat.StatusCode);
        Assert.AreEqual("service_adresses_indisponible", LireCorps(resultat).GetProperty("code").GetString());
    }

    [TestMethod]
    public async Task ConfirmeLAdresseChoisieEtEncodeSonIdentifiantDansUnSeulSegment()
    {
        const string id = "https://data.vlaanderen.be/id/adres/123/2023-11-01T17:10:43+01:00";
        using var handler = new BestAddressHandler(AdresseBest.Replace(IdentifiantBest, id, StringComparison.Ordinal));

        var resultat = await ConfirmerParIdentifiantAsync(handler, id);

        Assert.AreEqual(StatusCodes.Status200OK, resultat.StatusCode);
        Assert.AreEqual(id, LireCorps(resultat).GetProperty("identifiantBest").GetString());
        Assert.AreEqual(50.53674, LireCorps(resultat).GetProperty("coordonnees").GetProperty("latitude").GetDouble());
        Assert.AreEqual("https://best.example/addresses/https%3A%2F%2Fdata.vlaanderen.be%2Fid%2Fadres%2F123%2F2023-11-01T17%3A10%3A43%2B01%3A00",
            handler.Requete?.AbsoluteUri);
    }

    [TestMethod]
    [DataRow(HttpStatusCode.NotFound, "current", StatusCodes.Status422UnprocessableEntity, "adresse_introuvable")]
    [DataRow(HttpStatusCode.OK, "retired", StatusCodes.Status422UnprocessableEntity, "adresse_introuvable")]
    [DataRow(HttpStatusCode.ServiceUnavailable, "current", StatusCodes.Status503ServiceUnavailable, "service_adresses_indisponible")]
    public async Task ConfirmationParIdentifiantDistingueUneAdresseIntrouvableDUnePanne(
        HttpStatusCode statutBest, string statutAdresse, int statutAttendu, string codeAttendu)
    {
        string body = AdresseBest.Replace("\"current\"", $"\"{statutAdresse}\"", StringComparison.Ordinal);
        using var handler = new BestAddressHandler(body, statutBest);

        var resultat = await ConfirmerParIdentifiantAsync(handler, IdentifiantBest);

        Assert.AreEqual(statutAttendu, resultat.StatusCode);
        Assert.AreEqual(codeAttendu, LireCorps(resultat).GetProperty("code").GetString());
    }

    [TestMethod]
    public async Task ConfirmationParIdentifiantRefuseUneReponsePourUneAutreAdresse()
    {
        using var handler = new BestAddressHandler(AdresseBest);

        var resultat = await ConfirmerParIdentifiantAsync(handler, "geodata.wallonie.be/id/Address/456/1");

        Assert.AreEqual(StatusCodes.Status503ServiceUnavailable, resultat.StatusCode);
        Assert.AreEqual("service_adresses_indisponible", LireCorps(resultat).GetProperty("code").GetString());
    }

    [TestMethod]
    public async Task ConfirmationParIdentifiantRenvoieLAdresseSansCoordonneesDansLesCorrespondances()
    {
        using var handler = new BestAddressHandler(AdresseBest.Replace("50.53674", "null", StringComparison.Ordinal));

        var resultat = await ConfirmerParIdentifiantAsync(handler, IdentifiantBest);

        Assert.AreEqual(StatusCodes.Status422UnprocessableEntity, resultat.StatusCode);
        var body = LireCorps(resultat);
        Assert.AreEqual("coordonnees_indisponibles", body.GetProperty("code").GetString());
        var adresse = body.GetProperty("correspondances").EnumerateArray().Single();
        Assert.AreEqual(IdentifiantBest, adresse.GetProperty("identifiantBest").GetString());
    }

    private static async Task<ObjectResult> ConfirmerParIdentifiantAsync(BestAddressHandler handler, string identifiant)
    {
        using var client = new HttpClient(handler, disposeHandler: false) { BaseAddress = new Uri("https://best.example/") };
        var controller = new AdressesController(new BestAddressGeocoder(client));
        return (ObjectResult)await controller.ConfirmerParIdentifiantAsync(new ConfirmerAdresseParIdentifiantRequestDto
        {
            IdentifiantBest = identifiant
        }, CancellationToken.None);
    }

    private static async Task<ObjectResult> ConfirmerAsync(
        BestAddressHandler handler, string? identifiantRueBest = null, string? rue = "Rue du Trou du Sart")
    {
        using var client = new HttpClient(handler, disposeHandler: false) { BaseAddress = new Uri("https://best.example/") };
        var controller = new AdressesController(new BestAddressGeocoder(client));
        return (ObjectResult)await controller.ConfirmerAsync(new ConfirmerAdresseRequestDto
        {
            Rue = rue,
            IdentifiantRueBest = identifiantRueBest,
            Numero = "10",
            CodePostal = "5380"
        }, CancellationToken.None);
    }

    private static JsonElement LireCorps(ObjectResult resultat) =>
        JsonSerializer.SerializeToElement(resultat.Value, JsonSerializerOptions.Web);

    private static string ReponseBest(string adresses) => $$"""{"items":[{{adresses}}]}""";

    private static string AdresseAvecRue(string idRue) => AdresseBest.Replace("\"hasStreetName\":{",
        $"\"hasStreetName\":{{\"id\":\"{idRue}\",", StringComparison.Ordinal);

    private sealed class BestAddressHandler(string body, HttpStatusCode statut = HttpStatusCode.OK) : HttpMessageHandler
    {
        public Uri? Requete { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requete = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(statut)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
