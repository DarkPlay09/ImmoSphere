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

[TestClass]
public sealed class GestionAbonnementAgenceControllerTest
{
    private const string UserId = "identity-gestionnaire";
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private StubAbonnementAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubAbonnementAgenceService();
    }

    [TestMethod]
    public async Task AnonymousUserShouldGetUnauthorized()
    {
        var result = await CreateController(null).GetAbonnement(CancellationToken.None);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
        Assert.IsNull(_service.ReceivedUserId);
    }

    [TestMethod]
    public async Task NonManagerShouldGetForbidden()
    {
        _service.Erreur = new AgenceManagerRequiredException();

        var result = await CreateController(UserId).GetAbonnement(CancellationToken.None);

        var objet = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status403Forbidden, objet.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)objet.Value!).Code);
    }

    [TestMethod]
    public async Task ManagerWithoutAgencyShouldGetNotFound()
    {
        _service.Erreur = new AgenceNonRattacheeException();

        var result = await CreateController(UserId).GetAbonnement(CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.AgenceNotFound);
    }

    [TestMethod]
    public async Task GetAbonnementShouldReturnThePlanCapacitiesAndFeatures()
    {
        var result = await CreateController(UserId).GetAbonnement(CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        var souscription = json.GetProperty("subscription");
        Assert.AreEqual("ACTIVE", souscription.GetProperty("status").GetString());
        Assert.AreEqual("Premium", souscription.GetProperty("planName").GetString());
        Assert.AreEqual(30, souscription.GetProperty("durationDays").GetInt32());
        Assert.AreEqual("2027-11-04", souscription.GetProperty("endDate").GetString());
        Assert.AreEqual(JsonValueKind.Null, json.GetProperty("listingLimit").ValueKind);
        Assert.AreEqual(6, json.GetProperty("publishedListingsCount").GetInt32());
        Assert.AreEqual(3, json.GetProperty("agentsCount").GetInt32());
        var features = json.GetProperty("features");
        Assert.IsTrue(features.GetProperty("unlimitedListings").GetBoolean());
        Assert.IsTrue(features.GetProperty("aiImageEditing").GetBoolean());
        Assert.IsTrue(features.GetProperty("virtualTour360").GetBoolean());
        Assert.AreEqual(UserId, _service.ReceivedUserId);
    }

    [TestMethod]
    public async Task AgencyWithoutSubscriptionShouldGetFreeLimitOfTwoAndLockedAi()
    {
        _service.Abonnement = new AbonnementAgence(
            null,
            2,
            new CapacitesAgence(0, 1),
            new FonctionnalitesAbonnement(false, false, true));

        var result = await CreateController(UserId).GetAbonnement(CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.AreEqual(JsonValueKind.Null, json.GetProperty("subscription").ValueKind);
        Assert.AreEqual(2, json.GetProperty("listingLimit").GetInt32());
        Assert.IsFalse(json.GetProperty("features").GetProperty("aiImageEditing").GetBoolean());
        Assert.IsTrue(json.GetProperty("features").GetProperty("virtualTour360").GetBoolean());
    }

    [TestMethod]
    public async Task GetFormulesShouldReturnTheSinglePremiumPlan()
    {
        _service.Formules =
        [
            new FormuleAbonnementDisponible(
                2,
                "Premium",
                30,
                null,
                true,
                10m,
                new FonctionnalitesAbonnement(true, true, true)),
        ];

        var result = await CreateController(UserId).GetFormules(CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        var plans = json.GetProperty("plans");
        Assert.AreEqual(1, plans.GetArrayLength());
        Assert.AreEqual("Premium", plans[0].GetProperty("name").GetString());
        Assert.AreEqual(JsonValueKind.Null, plans[0].GetProperty("listingLimit").ValueKind);
        Assert.IsTrue(plans[0].GetProperty("isCurrent").GetBoolean());
        Assert.AreEqual(10m, plans[0].GetProperty("price").GetDecimal());
        Assert.IsTrue(plans[0].GetProperty("features").GetProperty("aiImageEditing").GetBoolean());
        Assert.IsFalse(json.GetProperty("paymentSimulationEnabled").GetBoolean());
    }

    [TestMethod]
    public async Task ResilierAbonnementShouldReturnUpdatedCancelledSubscription()
    {
        _service.Abonnement = new AbonnementAgence(
            new SouscriptionAgence("Premium", 30, new DateOnly(2026, 11, 4), new DateOnly(2027, 11, 4), StatutSouscriptionAgence.Resilie, 2),
            2,
            new CapacitesAgence(6, 3),
            new FonctionnalitesAbonnement(false, false, true));

        var result = await CreateController(UserId).ResilierAbonnement(CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.AreEqual("CANCELLED", json.GetProperty("subscription").GetProperty("status").GetString());
        Assert.AreEqual(2, json.GetProperty("listingLimit").GetInt32());
    }

    [TestMethod]
    public async Task ResilierAbonnementWhenAlreadyCancelledShouldReturnConflict()
    {
        _service.Erreur = new AbonnementDejaResilieException();

        var result = await CreateController(UserId).ResilierAbonnement(CancellationToken.None);

        AssertError<ConflictObjectResult>(result, ApiErrorCodes.SubscriptionAlreadyCancelled);
    }

    [TestMethod]
    public async Task ResilierAbonnementWithoutActivePlanShouldReturnConflict()
    {
        _service.Erreur = new AucunAbonnementActifException();

        var result = await CreateController(UserId).ResilierAbonnement(CancellationToken.None);

        AssertError<ConflictObjectResult>(result, ApiErrorCodes.NoActiveSubscription);
    }

    [TestMethod]
    public async Task ResilierAbonnementShouldReturnUnauthorizedForbiddenAndNotFound()
    {
        var unauth = await CreateController(null).ResilierAbonnement(CancellationToken.None);
        AssertError<UnauthorizedObjectResult>(unauth, ApiErrorCodes.AuthenticationRequired);

        _service.Erreur = new AgenceManagerRequiredException();
        var forbidden = (ObjectResult)await CreateController(UserId).ResilierAbonnement(CancellationToken.None);
        Assert.AreEqual(StatusCodes.Status403Forbidden, forbidden.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)forbidden.Value!).Code);

        _service.Erreur = new AgenceNonRattacheeException();
        var notFound = await CreateController(UserId).ResilierAbonnement(CancellationToken.None);
        AssertError<NotFoundObjectResult>(notFound, ApiErrorCodes.AgenceNotFound);
    }

    private static void AssertError<TResult>(IActionResult result, string code)
        where TResult : ObjectResult
    {
        Assert.IsInstanceOfType<TResult>(result);
        Assert.AreEqual(code, ((ApiError)((TResult)result).Value!).Code);
    }

    private GestionAbonnementAgenceController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new GestionAbonnementAgenceController(_service, new StubSouscriptionAgenceService(), NullLogger<GestionAbonnementAgenceController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubAbonnementAgenceService : IAbonnementAgenceService
    {
        public Exception? Erreur { get; set; }
        public string? ReceivedUserId { get; private set; }

        public AbonnementAgence Abonnement { get; set; } = new(
            new SouscriptionAgence("Premium", 30, new DateOnly(2026, 11, 4), new DateOnly(2027, 11, 4)),
            null,
            new CapacitesAgence(6, 3),
            new FonctionnalitesAbonnement(true, true, true));

        public IReadOnlyList<FormuleAbonnementDisponible> Formules { get; set; } = [];

        public Task<AbonnementAgence> GetAbonnementAsync(string identityUserId, CancellationToken cancellationToken)
        {
            ReceivedUserId = identityUserId;
            return Erreur is null ? Task.FromResult(Abonnement) : Task.FromException<AbonnementAgence>(Erreur);
        }

        public Task<IReadOnlyList<FormuleAbonnementDisponible>> GetFormulesAsync(string identityUserId, CancellationToken cancellationToken)
        {
            ReceivedUserId = identityUserId;
            return Erreur is null ? Task.FromResult(Formules) : Task.FromException<IReadOnlyList<FormuleAbonnementDisponible>>(Erreur);
        }

        public Task<AbonnementAgence> ResilierAbonnementAsync(string identityUserId, CancellationToken cancellationToken)
        {
            ReceivedUserId = identityUserId;
            return Erreur is null ? Task.FromResult(Abonnement) : Task.FromException<AbonnementAgence>(Erreur);
        }
    }
}
