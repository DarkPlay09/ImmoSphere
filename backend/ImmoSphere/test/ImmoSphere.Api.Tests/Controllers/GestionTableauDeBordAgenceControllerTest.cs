using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using ImmoSphere.Api.Controllers;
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
public sealed class GestionTableauDeBordAgenceControllerTest
{
    private const string UserId = "identity-gestionnaire";
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private StubTableauDeBordAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubTableauDeBordAgenceService();
    }

    [TestMethod]
    public async Task AnonymousUserShouldGetUnauthorized()
    {
        var result = await CreateController(null).GetTableauDeBord(CancellationToken.None);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
        Assert.IsNull(_service.ReceivedUserId);
    }

    [TestMethod]
    public async Task NonManagerShouldGetForbidden()
    {
        _service.Erreur = new AgenceManagerRequiredException();

        var result = await CreateController(UserId).GetTableauDeBord(CancellationToken.None);

        var objet = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status403Forbidden, objet.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)objet.Value!).Code);
    }

    [TestMethod]
    public async Task ManagerWithoutAgencyShouldGetNotFound()
    {
        _service.Erreur = new AgenceNonRattacheeException();

        var result = await CreateController(UserId).GetTableauDeBord(CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.AgenceNotFound);
    }

    [TestMethod]
    public async Task ManagerShouldGetCountersListsAndNoPrivateClientData()
    {
        var result = await CreateController(UserId).GetTableauDeBord(CancellationToken.None);

        Assert.AreEqual(UserId, _service.ReceivedUserId);
        var body = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        var counts = body.GetProperty("counts");
        Assert.AreEqual(32, counts.GetProperty("activeListings").GetInt32());
        Assert.AreEqual(4, counts.GetProperty("drafts").GetInt32());
        Assert.AreEqual(3, counts.GetProperty("pendingVisits").GetInt32());
        Assert.AreEqual(2, counts.GetProperty("pendingModifications").GetInt32());

        var demande = body.GetProperty("pendingRequests")[0];
        Assert.AreEqual(84, demande.GetProperty("id").GetInt32());
        Assert.AreEqual("Loick", demande.GetProperty("client").GetProperty("firstName").GetString());
        Assert.AreEqual(JsonValueKind.Null, demande.GetProperty("client").GetProperty("phone").ValueKind);
        Assert.AreEqual(JsonValueKind.Null, demande.GetProperty("client").GetProperty("email").ValueKind);

        var annonce = body.GetProperty("listings")[0];
        Assert.AreEqual(7, annonce.GetProperty("id").GetInt32());
        Assert.AreEqual("Publiee", annonce.GetProperty("publicationStatus").GetString());
        Assert.IsFalse(body.ToString().Contains("identity", StringComparison.OrdinalIgnoreCase));
    }

    private static void AssertError<TResult>(IActionResult result, string code)
        where TResult : ObjectResult
    {
        Assert.IsInstanceOfType<TResult>(result);
        Assert.AreEqual(code, ((ApiError)((TResult)result).Value!).Code);
    }

    private GestionTableauDeBordAgenceController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new GestionTableauDeBordAgenceController(_service, NullLogger<GestionTableauDeBordAgenceController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubTableauDeBordAgenceService : ITableauDeBordAgenceService
    {
        public Exception? Erreur { get; set; }
        public string? ReceivedUserId { get; private set; }

        public Task<TableauDeBordAgence> GetTableauDeBordAsync(string identityUserId, CancellationToken cancellationToken)
        {
            ReceivedUserId = identityUserId;
            var demande = new RendezVousAgence(
                84,
                new DateTime(2026, 10, 16, 12, 30, 0, DateTimeKind.Utc),
                30,
                StatutsRendezVous.Propose,
                false,
                true,
                new BienRendezVousAgence(100, "Appartement lumineux", null, "Quai de la Meuse", "48", "4000", "Liège", 285_000m, 94m, "B", "Vente"),
                new ClientRendezVousAgence("Loick", "Carlier", "+32 471 63 35 47", "loick@example.test"),
                new AgentRendezVousAgence(11, "Claire", "Renard", null));
            var annonce = new AnnonceAgence(
                7,
                "Appartement terrasse",
                null,
                new AdresseAnnonceAgence(null, "4000", "Liège"),
                new PrixAnnonceAgence(285_000m, 94m, "Vente"),
                StatutAnnonce.Publiee,
                "Disponible",
                false,
                null,
                new AgentResponsableAnnonce(11, "Claire", "Renard", null),
                false);
            var tableau = new TableauDeBordAgence(new CompteursTableauDeBordAgence(32, 4, 3, 2), [demande], [annonce]);
            return Erreur is null ? Task.FromResult(tableau) : Task.FromException<TableauDeBordAgence>(Erreur);
        }
    }
}
