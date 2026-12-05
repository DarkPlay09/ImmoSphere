using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class GestionRendezVousAgenceControllerTest
{
    private const string UserId = "identity-gestionnaire";
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);
    private static readonly RendezVousAgenceQueryDto SansFiltre = new();

    private StubRendezVousAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubRendezVousAgenceService();
    }

    [TestMethod]
    public async Task AnonymousUserShouldGetUnauthorized()
    {
        var result = await CreateController(null).GetRendezVous(SansFiltre, CancellationToken.None);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
        Assert.IsNull(_service.ReceivedUserId);
    }

    [TestMethod]
    public async Task NonManagerShouldGetForbidden()
    {
        _service.Erreur = new AgenceManagerRequiredException();

        var result = await CreateController(UserId).GetRendezVous(SansFiltre, CancellationToken.None);

        var objet = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status403Forbidden, objet.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)objet.Value!).Code);
    }

    [TestMethod]
    public async Task ManagerWithoutAgencyShouldGetNotFound()
    {
        _service.Erreur = new AgenceNonRattacheeException();

        var result = await CreateController(UserId).GetRendezVous(SansFiltre, CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.AgenceNotFound);
    }

    [TestMethod]
    public async Task AgentOfAnotherAgencyShouldGetBadRequestWithStableCode()
    {
        _service.Erreur = new ProfilAgenceInvalideException(RegleProfilAgence.ValeurInconnue, "Agent inconnu.");

        var result = await CreateController(UserId).GetRendezVous(new RendezVousAgenceQueryDto { Agent = 20 }, CancellationToken.None);

        AssertError<BadRequestObjectResult>(result, ApiErrorCodes.AgenceValueUnknown);
    }

    [TestMethod]
    public async Task GetRendezVousShouldPassFiltersAndReturnPageWithoutPrivateAgentData()
    {
        var query = new RendezVousAgenceQueryDto
        {
            Q = "carlier",
            Agent = 11,
            Bien = 100,
            Statut = "A_TRAITER",
            Periode = "CE_MOIS",
            Page = 1,
            PageSize = 10,
        };

        var result = await CreateController(UserId).GetRendezVous(query, CancellationToken.None);

        Assert.AreEqual(new FiltresRendezVousAgence("carlier", 11, 100, "A_TRAITER", "CE_MOIS", 1, 10), _service.ReceivedFiltres);
        var page = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.AreEqual(1, page.GetProperty("total").GetInt32());
        Assert.AreEqual(2, page.GetProperty("counts").GetProperty("pending").GetInt32());
        Assert.AreEqual(3, page.GetProperty("counts").GetProperty("upcomingThisWeek").GetInt32());

        var rdv = page.GetProperty("items")[0];
        Assert.AreEqual(StatutsRendezVous.Propose, rdv.GetProperty("status").GetString());
        Assert.AreEqual("Loick", rdv.GetProperty("client").GetProperty("firstName").GetString());
        Assert.AreEqual("Renard", rdv.GetProperty("agent").GetProperty("lastName").GetString());
        Assert.IsFalse(rdv.GetProperty("agent").TryGetProperty("email", out _));
        Assert.IsFalse(rdv.GetProperty("agent").TryGetProperty("phone", out _));
        Assert.IsFalse(rdv.GetProperty("isOwnListing").GetBoolean());
    }

    private static void AssertError<TResult>(IActionResult result, string code)
        where TResult : ObjectResult
    {
        Assert.IsInstanceOfType<TResult>(result);
        Assert.AreEqual(code, ((ApiError)((TResult)result).Value!).Code);
    }

    private GestionRendezVousAgenceController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new GestionRendezVousAgenceController(_service, NullLogger<GestionRendezVousAgenceController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubRendezVousAgenceService : IRendezVousAgenceService
    {
        public Exception? Erreur { get; set; }
        public string? ReceivedUserId { get; private set; }
        public FiltresRendezVousAgence? ReceivedFiltres { get; private set; }

        public Task<PageRendezVousAgence> ListRendezVousAsync(
            string identityUserId, FiltresRendezVousAgence filtres, CancellationToken cancellationToken)
        {
            (ReceivedUserId, ReceivedFiltres) = (identityUserId, filtres);
            var rdv = new RendezVousAgence(
                84,
                new DateTime(2026, 10, 16, 12, 30, 0, DateTimeKind.Utc),
                30,
                StatutsRendezVous.Propose,
                false,
                false,
                new BienRendezVousAgence(100, "Appartement lumineux", null, "Quai de la Meuse", "48", "4000", "Liège", 285_000m, 94m, "B", "Vente"),
                new ClientRendezVousAgence("Loick", "Carlier", "+32 471 63 35 47", "loick@example.test"),
                new AgentRendezVousAgence(11, "Claire", "Renard", null));
            var page = new PageRendezVousAgence(
                [rdv],
                1,
                1,
                10,
                new CompteursRendezVousAgence(2, 5, 10, 1, 1, 3),
                [new OptionBienRendezVousAgence(100, "Appartement lumineux")]);
            return Erreur is null ? Task.FromResult(page) : Task.FromException<PageRendezVousAgence>(Erreur);
        }

        public Task<int> CompterModificationsEnAttenteAsync(string identityUserId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
