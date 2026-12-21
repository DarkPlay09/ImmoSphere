using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

/// <summary>Souscription et renouvellement de l'abonnement de l'agence (UC24, US 24.2 et 24.4).</summary>
[TestClass]
public sealed class GestionAbonnementAgenceSouscriptionControllerTest
{
    private const string UserId = "identity-gestionnaire";
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);
    private static readonly SouscriptionAbonnementRequestDto Souscription = new() { PlanId = 2 };

    private StubSouscriptionAgenceService _souscriptions = null!;
    private AbonnementAgenceLuStub _abonnements = null!;

    [TestInitialize]
    public void Initialize()
    {
        _souscriptions = new StubSouscriptionAgenceService();
        _abonnements = new AbonnementAgenceLuStub();
    }

    [TestMethod]
    public async Task CheckoutReturnsPendingInsteadOfAnActiveSubscription()
    {
        var url = new Uri("https://checkout.stripe.com/c/pay/cs_test_example");
        _souscriptions.Erreur = new PaiementEnAttenteException(url);
        var controller = CreateController(UserId);
        var result = (ObjectResult)await controller.Renouveler(null, CancellationToken.None);
        Assert.AreEqual(202, result.StatusCode);
        var body = System.Text.Json.JsonSerializer.SerializeToElement(result.Value);
        Assert.AreEqual(url.AbsoluteUri, body.GetProperty("checkoutUrl").GetString());

        _souscriptions.Erreur = new CheckoutIndisponibleException(new InvalidOperationException());
        result = (ObjectResult)await controller.Renouveler(null, CancellationToken.None);
        Assert.AreEqual(503, result.StatusCode);
    }

    [TestMethod]
    public async Task SubscribeShouldReturnTheActiveSubscriptionWithItsDates()
    {
        var result = await CreateController(UserId).Souscrire(Souscription with { SimulateDecline = true }, CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        var souscription = json.GetProperty("subscription");
        Assert.AreEqual("ACTIVE", souscription.GetProperty("status").GetString());
        Assert.AreEqual("2026-12-04", souscription.GetProperty("startDate").GetString());
        Assert.AreEqual("2027-01-04", souscription.GetProperty("endDate").GetString());
        Assert.AreEqual(JsonValueKind.Null, json.GetProperty("listingLimit").ValueKind);
        Assert.AreEqual((UserId, 2, SimulationPaiement.Refus), (_souscriptions.ReceivedUserId, _souscriptions.ReceivedPlanId, _souscriptions.ReceivedSimulation));
    }

    [TestMethod]
    public async Task RenewWithoutBodyShouldRequestAnAcceptedPaymentAndReturnTheUpdatedSubscription()
    {
        var result = await CreateController(UserId).Renouveler(null, CancellationToken.None);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreEqual(SimulationPaiement.Acceptation, _souscriptions.ReceivedSimulation);
        Assert.IsTrue(_souscriptions.RenewCalled);
    }

    [TestMethod]
    public async Task AnonymousUserShouldGetUnauthorizedOnBothRoutes()
    {
        AssertError<UnauthorizedObjectResult>(
            await CreateController(null).Souscrire(Souscription, CancellationToken.None),
            ApiErrorCodes.AuthenticationRequired);
        AssertError<UnauthorizedObjectResult>(
            await CreateController(null).Renouveler(null, CancellationToken.None),
            ApiErrorCodes.AuthenticationRequired);
        Assert.IsNull(_souscriptions.ReceivedUserId);
    }

    [TestMethod]
    public async Task NonManagerShouldGetForbiddenAndManagerWithoutAgencyNotFound()
    {
        _souscriptions.Erreur = new AgenceManagerRequiredException();
        var forbidden = (ObjectResult)await CreateController(UserId).Souscrire(Souscription, CancellationToken.None);
        Assert.AreEqual(StatusCodes.Status403Forbidden, forbidden.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)forbidden.Value!).Code);

        _souscriptions.Erreur = new AgenceNonRattacheeException();
        AssertError<NotFoundObjectResult>(
            await CreateController(UserId).Renouveler(null, CancellationToken.None),
            ApiErrorCodes.AgenceNotFound);
    }

    [TestMethod]
    public async Task BusinessRefusalsShouldMapToStableCodes()
    {
        await AssertSubscribeError<NotFoundObjectResult>(new FormuleIntrouvableException(), ApiErrorCodes.PlanNotFound);
        await AssertSubscribeError<ConflictObjectResult>(new AbonnementDejaActifException(), ApiErrorCodes.SubscriptionAlreadyActive);
        await AssertSubscribeError<ConflictObjectResult>(new FormuleNonSouscriptibleException(), ApiErrorCodes.PlanNotSubscribable);

        _souscriptions.Erreur = new AucunAbonnementActifException();
        AssertError<ConflictObjectResult>(await CreateController(UserId).Renouveler(null, CancellationToken.None), ApiErrorCodes.NoActiveSubscription);
        _souscriptions.Erreur = new SouscriptionModifieeException();
        AssertError<ConflictObjectResult>(await CreateController(UserId).Renouveler(null, CancellationToken.None), ApiErrorCodes.SubscriptionChanged);
    }

    [TestMethod]
    public async Task DeclinedPaymentShouldReturn402WithStableCode()
    {
        _souscriptions.Erreur = new PaiementRefuseException();

        var result = (ObjectResult)await CreateController(UserId).Souscrire(Souscription, CancellationToken.None);

        Assert.AreEqual(StatusCodes.Status402PaymentRequired, result.StatusCode);
        Assert.AreEqual(ApiErrorCodes.PaymentDeclined, ((ApiError)result.Value!).Code);
        Assert.IsFalse(_abonnements.Lu);
    }

    [TestMethod]
    public async Task CatalogueShouldExposePaymentSimulationAvailability()
    {
        _souscriptions.SimulationDeRefusDisponible = true;

        var result = await CreateController(UserId).GetFormules(CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.IsTrue(json.GetProperty("paymentSimulationEnabled").GetBoolean());
    }

    private async Task AssertSubscribeError<TResult>(Exception erreur, string code)
        where TResult : ObjectResult
    {
        _souscriptions.Erreur = erreur;
        AssertError<TResult>(await CreateController(UserId).Souscrire(Souscription, CancellationToken.None), code);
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

        return new GestionAbonnementAgenceController(_abonnements, _souscriptions, NullLogger<GestionAbonnementAgenceController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    /// <summary>Abonnement relu après l'opération payante.</summary>
    private sealed class AbonnementAgenceLuStub : IAbonnementAgenceService
    {
        public bool Lu { get; private set; }

        public Task<AbonnementAgence> GetAbonnementAsync(string identityUserId, CancellationToken cancellationToken)
        {
            Lu = true;
            return Task.FromResult(new AbonnementAgence(
                new SouscriptionAgence("Premium", 30, new DateOnly(2026, 12, 4), new DateOnly(2027, 1, 4)),
                null,
                new CapacitesAgence(6, 3),
                new FonctionnalitesAbonnement(true, true, true)));
        }

        public Task<IReadOnlyList<FormuleAbonnementDisponible>> GetFormulesAsync(string identityUserId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FormuleAbonnementDisponible>>([]);

        public Task<AbonnementAgence> ResilierAbonnementAsync(string identityUserId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}

/// <summary>Service de souscription factice partagé par les tests du contrôleur d'abonnement.</summary>
internal sealed class StubSouscriptionAgenceService : ISouscriptionAgenceService
{
    public Exception? Erreur { get; set; }
    public bool SimulationDeRefusDisponible { get; set; }
    public string? ReceivedUserId { get; private set; }
    public int? ReceivedPlanId { get; private set; }
    public SimulationPaiement? ReceivedSimulation { get; private set; }
    public bool RenewCalled { get; private set; }

    public Task SouscrireAsync(string identityUserId, int formuleId, SimulationPaiement simulation, CancellationToken cancellationToken)
    {
        (ReceivedUserId, ReceivedPlanId, ReceivedSimulation) = (identityUserId, formuleId, simulation);
        return Erreur is null ? Task.CompletedTask : Task.FromException(Erreur);
    }

    public Task RenouvelerAsync(string identityUserId, SimulationPaiement simulation, CancellationToken cancellationToken)
    {
        (ReceivedUserId, ReceivedSimulation, RenewCalled) = (identityUserId, simulation, true);
        return Erreur is null ? Task.CompletedTask : Task.FromException(Erreur);
    }
}
