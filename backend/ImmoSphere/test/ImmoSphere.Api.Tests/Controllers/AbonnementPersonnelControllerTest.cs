using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Abonnement;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class AbonnementPersonnelControllerTest
{
    private const string UserId = "identity-particulier";
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private StubAbonnementPersonnelService _service = null!;
    private StubVerificationAccesPremiumService _acces = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubAbonnementPersonnelService();
        _acces = new StubVerificationAccesPremiumService();
    }

    [TestMethod]
    public async Task CheckoutReturnsPendingInsteadOfAnActiveSubscription()
    {
        var url = new Uri("https://checkout.stripe.com/c/pay/cs_test_example");
        _service.Erreur = new PaiementEnAttenteException(url);
        var controller = CreateController(UserId);
        var result = (ObjectResult)await controller.Renouveler(null, CancellationToken.None);
        Assert.AreEqual(202, result.StatusCode);
        var body = System.Text.Json.JsonSerializer.SerializeToElement(result.Value);
        Assert.AreEqual(url.AbsoluteUri, body.GetProperty("checkoutUrl").GetString());

        _service.Erreur = new CheckoutIndisponibleException(new InvalidOperationException());
        result = (ObjectResult)await controller.Renouveler(null, CancellationToken.None);
        Assert.AreEqual(503, result.StatusCode);
    }

    [TestMethod]
    public async Task GetStatutShouldExposeFeaturesForAnyAuthenticatedAccount()
    {
        _acces.Statut = new StatutFonctionnalitesCompte(
            EstPremium: false,
            NomFormule: null,
            Fonctionnalites: new FonctionnalitesAbonnement(false, false, true),
            EstMembreAgence: true,
            EstGestionnaireAgence: false);

        var result = await CreateController(UserId).GetStatut(CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.IsFalse(json.GetProperty("isPremium").GetBoolean());
        Assert.IsFalse(json.GetProperty("features").GetProperty("aiImageEditing").GetBoolean());
        Assert.IsTrue(json.GetProperty("features").GetProperty("virtualTour360").GetBoolean());
        Assert.IsTrue(json.GetProperty("isAgencyMember").GetBoolean());
        Assert.IsFalse(json.GetProperty("isAgencyManager").GetBoolean());
    }

    [TestMethod]
    public async Task GetAbonnementShouldReturnParticularSubscriptionAndFeatures()
    {
        var result = await CreateController(UserId).GetAbonnement(CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.AreEqual(2, json.GetProperty("listingLimit").GetInt32());
        Assert.AreEqual(1, json.GetProperty("publishedListingsCount").GetInt32());
        Assert.IsFalse(json.GetProperty("features").GetProperty("aiImageEditing").GetBoolean());
        Assert.IsTrue(json.GetProperty("features").GetProperty("virtualTour360").GetBoolean());
    }

    [TestMethod]
    public async Task AgencyMemberCallingPersonalRoutesShouldGetForbidden()
    {
        _service.Erreur = new AbonnementPersonnelReserveAuxParticuliersException();

        var result = (ObjectResult)await CreateController(UserId).GetAbonnement(CancellationToken.None);

        Assert.AreEqual(StatusCodes.Status403Forbidden, result.StatusCode);
        Assert.AreEqual(ApiErrorCodes.PersonalSubscriptionOnly, ((ApiError)result.Value!).Code);
    }

    [TestMethod]
    public async Task SubscribeAndRenewShouldReturnUpdatedSubscriptionOrPaymentDeclined()
    {
        var ok = await CreateController(UserId).Souscrire(new SouscriptionAbonnementRequestDto { PlanId = 1 }, CancellationToken.None);
        Assert.IsInstanceOfType<OkObjectResult>(ok);

        _service.Erreur = new PaiementRefuseException();
        var declined = (ObjectResult)await CreateController(UserId).Renouveler(null, CancellationToken.None);
        Assert.AreEqual(StatusCodes.Status402PaymentRequired, declined.StatusCode);
        Assert.AreEqual(ApiErrorCodes.PaymentDeclined, ((ApiError)declined.Value!).Code);
    }

    private AbonnementPersonnelController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new AbonnementPersonnelController(_service, _acces)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubAbonnementPersonnelService : IAbonnementPersonnelService
    {
        public bool SimulationDeRefusDisponible => true;
        public Exception? Erreur { get; set; }

        public AbonnementPersonnel Abonnement { get; set; } = new(
            null,
            2,
            1,
            new FonctionnalitesAbonnement(false, false, true));

        public Task<AbonnementPersonnel> GetAbonnementAsync(string identityUserId, CancellationToken cancellationToken) =>
            Erreur is null ? Task.FromResult(Abonnement) : Task.FromException<AbonnementPersonnel>(Erreur);

        public Task<IReadOnlyList<FormuleAbonnementDisponible>> GetFormulesAsync(string identityUserId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FormuleAbonnementDisponible>>([
                new FormuleAbonnementDisponible(1, "Premium", 30, null, false, 10m, new FonctionnalitesAbonnement(true, true, true)),
            ]);

        public Task<AbonnementPersonnel> SouscrireAsync(string identityUserId, int formuleId, SimulationPaiement simulation, CancellationToken cancellationToken) =>
            Erreur is null ? Task.FromResult(Abonnement) : Task.FromException<AbonnementPersonnel>(Erreur);

        public Task<AbonnementPersonnel> RenouvelerAsync(string identityUserId, SimulationPaiement simulation, CancellationToken cancellationToken) =>
            Erreur is null ? Task.FromResult(Abonnement) : Task.FromException<AbonnementPersonnel>(Erreur);

        public Task<AbonnementPersonnel> ResilierAsync(string identityUserId, CancellationToken cancellationToken) =>
            Erreur is null ? Task.FromResult(Abonnement) : Task.FromException<AbonnementPersonnel>(Erreur);
    }

    private sealed class StubVerificationAccesPremiumService : IVerificationAccesPremiumService
    {
        public StatutFonctionnalitesCompte Statut { get; set; } = new(
            false, null, new FonctionnalitesAbonnement(false, false, true), false, false);

        public Task<StatutFonctionnalitesCompte> GetStatutCompteAsync(string identityUserId, CancellationToken cancellationToken) =>
            Task.FromResult(Statut);

        public Task<bool> PeutModifierLesImagesParIaAsync(string identityUserId, CancellationToken cancellationToken) =>
            Task.FromResult(Statut.Fonctionnalites.RetouchePhotoIa);
    }
}
