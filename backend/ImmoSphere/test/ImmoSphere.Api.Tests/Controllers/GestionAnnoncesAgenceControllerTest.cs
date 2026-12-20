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
public sealed class GestionAnnoncesAgenceControllerTest
{
    private const string UserId = "identity-gestionnaire";
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);
    private static readonly AnnoncesAgenceQueryDto SansFiltre = new();

    private StubAnnoncesAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubAnnoncesAgenceService();
    }

    [TestMethod]
    public async Task AnonymousUserShouldGetUnauthorized()
    {
        var result = await CreateController(null).GetAnnonces(SansFiltre, CancellationToken.None);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
        Assert.IsNull(_service.ReceivedUserId);
    }

    [TestMethod]
    public async Task NonManagerShouldGetForbidden()
    {
        _service.Erreur = new AgenceManagerRequiredException();

        var result = await CreateController(UserId).GetAnnonces(SansFiltre, CancellationToken.None);

        var objet = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status403Forbidden, objet.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)objet.Value!).Code);
    }

    [TestMethod]
    public async Task ManagerWithoutAgencyShouldGetNotFound()
    {
        _service.Erreur = new AgenceNonRattacheeException();

        var result = await CreateController(UserId).GetAnnonces(SansFiltre, CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.AgenceNotFound);
    }

    [TestMethod]
    public async Task AgentOfAnotherAgencyShouldGetBadRequestWithItsCode()
    {
        _service.Erreur = new ProfilAgenceInvalideException(RegleProfilAgence.ValeurInconnue, "Agent inconnu.");

        var result = await CreateController(UserId).GetAnnonces(new AnnoncesAgenceQueryDto { Agent = 20 }, CancellationToken.None);

        AssertError<BadRequestObjectResult>(result, ApiErrorCodes.AgenceValueUnknown);
    }

    [TestMethod]
    public async Task GetAnnoncesShouldPassTheFiltersAndReturnThePageWithTheAgent()
    {
        var query = new AnnoncesAgenceQueryDto { Q = "liège", Agent = 11, Statut = "PUBLIEE", Tri = "PRIX_CROISSANT", Page = 2, PageSize = 6 };

        var result = await CreateController(UserId).GetAnnonces(query, CancellationToken.None);

        Assert.AreEqual(new FiltresAnnoncesAgence("liège", 11, "PUBLIEE", null, null, "PRIX_CROISSANT", 2, 6), _service.ReceivedFiltres);
        var page = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.AreEqual(13, page.GetProperty("total").GetInt32());
        Assert.AreEqual(4, page.GetProperty("counts").GetProperty("published").GetInt32());
        Assert.AreEqual(1, page.GetProperty("indicators").GetProperty("soldThisQuarter").GetInt32());
        var annonce = page.GetProperty("items")[0];
        Assert.AreEqual("Publiee", annonce.GetProperty("publicationStatus").GetString());
        Assert.AreEqual("Sous option", annonce.GetProperty("commercialStatus").GetString());
        Assert.AreEqual("Renard", annonce.GetProperty("agent").GetProperty("lastName").GetString());
        Assert.IsFalse(annonce.GetProperty("agent").TryGetProperty("email", out _));
        Assert.IsFalse(annonce.GetProperty("isOwnListing").GetBoolean());
    }

    private static void AssertError<TResult>(IActionResult result, string code)
        where TResult : ObjectResult
    {
        Assert.IsInstanceOfType<TResult>(result);
        Assert.AreEqual(code, ((ApiError)((TResult)result).Value!).Code);
    }

    private GestionAnnoncesAgenceController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new GestionAnnoncesAgenceController(_service, NullLogger<GestionAnnoncesAgenceController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubAnnoncesAgenceService : IAnnoncesAgenceService
    {
        public Exception? Erreur { get; set; }
        public string? ReceivedUserId { get; private set; }
        public FiltresAnnoncesAgence? ReceivedFiltres { get; private set; }

        public Task<PageAnnoncesAgence> ListAnnoncesAsync(
            string identityUserId, FiltresAnnoncesAgence filtres, CancellationToken cancellationToken)
        {
            (ReceivedUserId, ReceivedFiltres) = (identityUserId, filtres);
            var annonce = new AnnonceAgence(
                103,
                "Appartement lumineux",
                null,
                new AdresseAnnonceAgence(null, "4000", "Liège"),
                new PrixAnnonceAgence(285_000m, 115m, "Vente"),
                StatutAnnonce.Publiee,
                EtatsCommerciauxBien.SousOption,
                false,
                null,
                new AgentResponsableAnnonce(11, "Claire", "Renard", null),
                false);
            var page = new PageAnnoncesAgence(
                [annonce], 13, 2, 6, new CompteursAnnoncesAgence(13, 4, 3, 2, 1), new IndicateursAnnoncesAgence(4, 1, 3, 1));
            return Erreur is null ? Task.FromResult(page) : Task.FromException<PageAnnoncesAgence>(Erreur);
        }

        public StatutReattributionAnnonceAgence StatutReattribution { get; set; } = StatutReattributionAnnonceAgence.Reattribuee;

        public Task<StatutReattributionAnnonceAgence> ReattribuerAgentAsync(
            string identityUserId, int bienId, int nouvelAgentId, CancellationToken cancellationToken) =>
            Erreur is null
                ? Task.FromResult(StatutReattribution)
                : Task.FromException<StatutReattributionAnnonceAgence>(Erreur);
    }
}
