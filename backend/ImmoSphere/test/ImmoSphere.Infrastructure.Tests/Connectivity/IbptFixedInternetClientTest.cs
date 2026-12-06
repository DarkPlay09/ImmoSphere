using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using ImmoSphere.Infrastructure.Connectivity;
using Microsoft.AspNetCore.WebUtilities;

namespace ImmoSphere.Infrastructure.Tests.Connectivity;

[TestClass]
public sealed class IbptFixedInternetClientTest
{
    private const double Latitude = 50.53673829067858;
    private const double Longitude = 4.969136330867048;
    private const string Proximus = "dp_landline_details:Proximus";
    private const string Voo = "dp_landline_details:VOO";
    private const string Wyre = "dp_landline_details:Wyre";
    private const string Neighbour = """
        {"type":"Feature","geometry":{"type":"Point","coordinates":[4.9695,50.53673833]},
         "properties":{"Network":"xDSL","Technology":"VDSL","Download":"50 - 100 Mbps","Upload":"10 - 20 Mbps"}}
        """;
    private const string Fernelmont = """
        {"type":"Feature","geometry":{"type":"Point","coordinates":[4.96913633,50.53673833]},
         "properties":{"Network":"FTTH/B","Technology":"XGSPON",
                       "Download":"8500 - 10000 Mbps","Upload":"5000 - 8500 Mbps"}}
        """;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task InterrogeLesTroisCouchesEtRetientLePointProximusLePlusProche()
    {
        using var handler = new WmsHandler(layer =>
            CreateHttpResponse(CreateResponse(layer == Proximus ? Neighbour + "," + Fernelmont : "")));
        using HttpClient http = CreateHttpClient(handler);

        IReadOnlyList<FixedInternetCoverage> coverage = await new IbptFixedInternetClient(http)
            .GetCoverageAsync(Latitude, Longitude, TestContext.CancellationTokenSource.Token);

        Assert.AreEqual(new FixedInternetCoverage(
            "proximus", "Proximus", "FTTH/B", "XGSPON", "8500 - 10000 Mbps", "5000 - 8500 Mbps"), coverage.Single());
        CollectionAssert.AreEquivalent(new[] { Proximus, Voo, Wyre }, handler.Requests.Keys.ToArray());

        Uri uri = handler.Requests[Proximus];
        Assert.AreEqual("/geoserver/wms", uri.AbsolutePath);
        var query = QueryHelpers.ParseQuery(uri.Query);
        Assert.AreEqual("WMS", query["SERVICE"].ToString());
        Assert.AreEqual("1.1.1", query["VERSION"].ToString());
        Assert.AreEqual("GetFeatureInfo", query["REQUEST"].ToString());
        Assert.AreEqual("EPSG:4326", query["SRS"].ToString());
        string[] bounds = query["BBOX"].ToString().Split(',');
        Assert.HasCount(4, bounds);
        Assert.AreEqual(Longitude - 0.001, double.Parse(bounds[0], CultureInfo.InvariantCulture), 1e-12);
        Assert.AreEqual(Latitude - 0.001, double.Parse(bounds[1], CultureInfo.InvariantCulture), 1e-12);
        Assert.AreEqual(Longitude + 0.001, double.Parse(bounds[2], CultureInfo.InvariantCulture), 1e-12);
        Assert.AreEqual(Latitude + 0.001, double.Parse(bounds[3], CultureInfo.InvariantCulture), 1e-12);
        Assert.AreEqual("101", query["WIDTH"].ToString());
        Assert.AreEqual("101", query["HEIGHT"].ToString());
        Assert.AreEqual("50", query["X"].ToString());
        Assert.AreEqual("50", query["Y"].ToString());
        Assert.AreEqual("application/json", query["INFO_FORMAT"].ToString());
    }

    [TestMethod]
    public async Task RattacheChaqueDebitAuBonReseau()
    {
        using var handler = new WmsHandler(layer =>
        {
            string download = layer switch
            {
                Proximus => "8500 - 10000 Mbps",
                Voo => "400 - 1000 Mbps",
                Wyre => "1000 - 2000 Mbps",
                _ => throw new InvalidOperationException(layer)
            };
            return CreateHttpResponse(CreateResponse(Fernelmont.Replace("8500 - 10000 Mbps", download)));
        });
        using HttpClient http = CreateHttpClient(handler);

        IReadOnlyList<FixedInternetCoverage> coverage = await new IbptFixedInternetClient(http)
            .GetCoverageAsync(Latitude, Longitude, TestContext.CancellationTokenSource.Token);

        Assert.HasCount(3, coverage);
        Assert.AreEqual("8500 - 10000 Mbps", coverage.Single(c => c.NetworkOperator == "Proximus").DownloadRange);
        Assert.AreEqual("400 - 1000 Mbps", coverage.Single(c => c.NetworkOperator == "VOO / Orange").DownloadRange);
        Assert.AreEqual("1000 - 2000 Mbps", coverage.Single(c => c.NetworkOperator == "Telenet / Wyre").DownloadRange);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(Neighbour)]
    public async Task NeRenseignePasLeBienSansPointSuffisammentProche(string features)
    {
        using var handler = new WmsHandler(_ => CreateHttpResponse(CreateResponse(features)));
        using HttpClient http = CreateHttpClient(handler);

        Assert.IsEmpty(await new IbptFixedInternetClient(http).GetCoverageAsync(
            Latitude, Longitude, TestContext.CancellationTokenSource.Token));
    }

    [TestMethod]
    public async Task PropageUnePanneHttp()
    {
        using var handler = new WmsHandler(layer => layer == Voo
            ? CreateHttpResponse("", HttpStatusCode.ServiceUnavailable)
            : CreateHttpResponse(CreateResponse(Fernelmont)));
        using HttpClient http = CreateHttpClient(handler);

        HttpRequestException error = await Assert.ThrowsExactlyAsync<HttpRequestException>(() =>
            new IbptFixedInternetClient(http).GetCoverageAsync(
                Latitude, Longitude, TestContext.CancellationTokenSource.Token));

        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, error.StatusCode);
    }

    [TestMethod]
    public async Task DistingueUneErreurWmsRetourneeAvecUnStatut200()
    {
        using var handler = new WmsHandler(_ =>
            CreateHttpResponse("<ServiceExceptionReport/>", mediaType: "text/xml"));
        using HttpClient http = CreateHttpClient(handler);

        await Assert.ThrowsAsync<JsonException>(() => new IbptFixedInternetClient(http).GetCoverageAsync(
            Latitude, Longitude, TestContext.CancellationTokenSource.Token));
    }

    private static string CreateResponse(string features) =>
        $$"""{"type":"FeatureCollection","features":[{{features}}]}""";

    private static HttpClient CreateHttpClient(HttpMessageHandler handler) =>
        new(handler, disposeHandler: false) { BaseAddress = new Uri("https://geo.bipt-data.be/") };

    private static HttpResponseMessage CreateHttpResponse(
        string body, HttpStatusCode status = HttpStatusCode.OK, string mediaType = "application/json") =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) };

    private sealed class WmsHandler(Func<string, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public ConcurrentDictionary<string, Uri> Requests { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.AreEqual(HttpMethod.Get, request.Method);
            Assert.IsNull(request.Content);
            Uri uri = request.RequestUri!;
            var query = QueryHelpers.ParseQuery(uri.Query);
            string layer = query["LAYERS"].ToString();
            Assert.AreEqual(layer, query["QUERY_LAYERS"].ToString());
            Assert.IsTrue(Requests.TryAdd(layer, uri));
            return Task.FromResult(respond(layer));
        }
    }
}
