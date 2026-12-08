using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

/// <summary>Page « Mon profil » de l'espace agence (UC26, US 26.10).</summary>
[TestClass]
public sealed class GestionProfilAgentControllerTest
{
    private const string UserId = "identity-agent";
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private StubProfilAgentService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubProfilAgentService();
    }

    [TestMethod]
    public async Task AnonymousUserShouldGetUnauthorized()
    {
        var result = await CreateController(null).GetProfil(CancellationToken.None);

        Assert.IsInstanceOfType<UnauthorizedObjectResult>(result);
        Assert.AreEqual(ApiErrorCodes.AuthenticationRequired, ((ApiError)((ObjectResult)result).Value!).Code);
        Assert.IsNull(_service.ReceivedUserId);
    }

    [TestMethod]
    public async Task UserWithoutAgencyShouldGetNotFound()
    {
        _service.Erreur = new AgenceNonRattacheeException();

        var result = await CreateController(UserId).GetProfil(CancellationToken.None);

        Assert.IsInstanceOfType<NotFoundObjectResult>(result);
        Assert.AreEqual(ApiErrorCodes.AgenceNotFound, ((ApiError)((ObjectResult)result).Value!).Code);
    }

    [TestMethod]
    public async Task AgentShouldGetIdentityAgencyAndStats()
    {
        var result = await CreateController(UserId).GetProfil(CancellationToken.None);

        Assert.AreEqual(UserId, _service.ReceivedUserId);
        var body = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.AreEqual("Thomas", body.GetProperty("givenName").GetString());
        Assert.AreEqual("Dupont", body.GetProperty("name").GetString());
        Assert.AreEqual("thomas@horizon.be", body.GetProperty("email").GetString());
        Assert.IsTrue(body.GetProperty("emailVerified").GetBoolean());
        Assert.AreEqual("+3242205870", body.GetProperty("phoneNumber").GetString());
        Assert.IsFalse(body.GetProperty("isManager").GetBoolean());

        var agence = body.GetProperty("agency");
        Assert.AreEqual("Horizon Immo Liège", agence.GetProperty("name").GetString());
        Assert.AreEqual("508.214", agence.GetProperty("ipiNumber").GetString());

        var stats = body.GetProperty("stats");
        Assert.AreEqual(24, stats.GetProperty("activeListings").GetInt32());
        Assert.AreEqual(42, stats.GetProperty("visitsThisMonth").GetInt32());
        Assert.AreEqual(4.9, stats.GetProperty("averageRating").GetDouble());
        Assert.AreEqual(12, stats.GetProperty("reviewCount").GetInt32());
    }

    private GestionProfilAgentController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new GestionProfilAgentController(_service, NullLogger<GestionProfilAgentController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubProfilAgentService : IProfilAgentService
    {
        public Exception? Erreur { get; set; }
        public string? ReceivedUserId { get; private set; }

        public Task<ProfilAgent> GetProfilAsync(string identityUserId, CancellationToken cancellationToken)
        {
            ReceivedUserId = identityUserId;
            if (Erreur is not null)
            {
                throw Erreur;
            }

            return Task.FromResult(new ProfilAgent(
                new IdentiteAgent("Thomas", "Dupont", "thomas@horizon.be", true, "+3242205870", null, false),
                new AgenceDeLAgent(3, "Horizon Immo Liège", "508.214", null),
                new StatistiquesAgent(24, 42, 4.9, 12)));
        }
    }
}
