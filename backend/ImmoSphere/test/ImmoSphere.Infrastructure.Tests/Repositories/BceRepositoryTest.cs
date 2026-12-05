using System.Net;
using System.Text;
using ImmoSphere.Domain.Exceptions.Auth;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public class BceRepositoryTest
{
    private const string Number = "0999999922";
    private const string ActiveCompany = """
        {"meta":{"status":"ok"},"data":{"cbe_number":"0999999922","status":"active","activities":[{"code":"69102"}]}}
        """;

    [TestMethod]
    public async Task ActiveCompanyIsReadWithoutAuthentication()
    {
        using var handler = new FakeHandler(HttpStatusCode.OK, ActiveCompany);
        using var client = CreateClient(handler);
        var result = await new BceRepository(client, NullLogger<BceRepository>.Instance).GetCompanyAsync(Number);
        Assert.IsNotNull(result);
        Assert.AreEqual("AC", result.Status);
        CollectionAssert.AreEqual(new[] { "69102" }, result.ActivityCodes.ToArray());
        Assert.AreEqual($"https://api.busibee.be/enterprises/{Number}", handler.Url);
        Assert.IsFalse(handler.HasAuthentication);
    }

    [TestMethod]
    public async Task InactiveCompanyIsNotMappedToActive()
    {
        using var handler = new FakeHandler(HttpStatusCode.OK, ActiveCompany.Replace("\"active\"", "\"inactive\""));
        using var client = CreateClient(handler);
        var result = await new BceRepository(client, NullLogger<BceRepository>.Instance).GetCompanyAsync(Number);
        Assert.IsNotNull(result);
        Assert.AreNotEqual("AC", result.Status);
    }

    [TestMethod]
    public async Task MissingCompanyReturnsNull()
    {
        using var handler = new FakeHandler(HttpStatusCode.NotFound, "{}");
        using var client = CreateClient(handler);
        Assert.IsNull(await new BceRepository(client, NullLogger<BceRepository>.Instance).GetCompanyAsync(Number));
    }

    [TestMethod]
    [DataRow(429)]
    [DataRow(500)]
    [DataRow(503)]
    public async Task UnavailableApiThrowsExpectedException(int status)
    {
        using var handler = new FakeHandler((HttpStatusCode)status, "{}");
        using var client = CreateClient(handler);
        await Assert.ThrowsExactlyAsync<RegisterException.BceUnavailableException>(() =>
            new BceRepository(client, NullLogger<BceRepository>.Instance).GetCompanyAsync(Number));
    }

    [TestMethod]
    [DataRow("not-json")]
    [DataRow("{}")]
    [DataRow("{\"meta\":{\"status\":\"ok\"},\"data\":{\"cbe_number\":\"wrong\",\"status\":\"active\",\"activities\":[]}}")]
    [DataRow("{\"meta\":{\"status\":\"ok\"},\"data\":{\"cbe_number\":\"0999999922\",\"status\":\"active\"}}")]
    public async Task InvalidResponseCannotValidateCompany(string body)
    {
        using var handler = new FakeHandler(HttpStatusCode.OK, body);
        using var client = CreateClient(handler);
        await Assert.ThrowsExactlyAsync<RegisterException.BceUnavailableException>(() =>
            new BceRepository(client, NullLogger<BceRepository>.Instance).GetCompanyAsync(Number));
    }

    private static HttpClient CreateClient(HttpMessageHandler handler) =>
        new(handler) { BaseAddress = new Uri("https://api.busibee.be/") };

    private sealed class FakeHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public string? Url { get; private set; }
        public bool HasAuthentication { get; private set; }

        // Signature imposée par HttpMessageHandler, uniquement pour simuler HTTP dans les tests.
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri?.ToString();
            HasAuthentication = request.Headers.Authorization != null ||
                                request.Headers.Contains("X-API-Key") || request.Headers.Contains("X-API-Secret");
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
