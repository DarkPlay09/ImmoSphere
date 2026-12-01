using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Errors;
using ImmoSphere.Api.Dtos.AchatsAvis;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class AvisVenteControllerTest
{
    private const string UserId = "identity-acheteur";
    private const int VenteId = 12;
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);
    private static readonly DateTime Publication = new(2026, 10, 1, 9, 30, 0, DateTimeKind.Utc);

    private StubAvisVenteService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubAvisVenteService();
    }

    [TestMethod]
    public async Task GetMesAchatsShouldReturnOkWithTheContractJson()
    {
        _service.Achats =
        [
            new AchatAvis
            {
                VenteId = VenteId,
                DateVente = new DateTime(2026, 6, 15, 10, 0, 0, DateTimeKind.Utc),
                Bien = new BienAchete { Id = 4, Titre = "Villa", Ville = "Spa", ImageUrl = "/images/villa.png" },
                NomVendeur = "Noah L.",
                Avis = Avis(),
            },
            new AchatAvis { VenteId = 13, Bien = new BienAchete { Id = 6, Titre = "Maison" } },
        ];

        var result = await CreateController(UserId).GetMesAchats(CancellationToken.None);

        var ok = (OkObjectResult)result;
        var json = JsonSerializer.SerializeToElement(ok.Value, WebJson);
        var premier = json[0];
        Assert.AreEqual(VenteId, premier.GetProperty("venteId").GetInt32());
        Assert.AreEqual("2026-06-15T10:00:00Z", premier.GetProperty("purchasedAt").GetString());
        Assert.AreEqual("Villa", premier.GetProperty("bien").GetProperty("title").GetString());
        Assert.AreEqual("Spa", premier.GetProperty("bien").GetProperty("city").GetString());
        Assert.AreEqual("/images/villa.png", premier.GetProperty("bien").GetProperty("imageUrl").GetString());
        Assert.AreEqual("Noah L.", premier.GetProperty("sellerName").GetString());
        AssertReviewJson(premier.GetProperty("review"));
        Assert.AreEqual(JsonValueKind.Null, json[1].GetProperty("review").ValueKind);
        Assert.AreEqual(UserId, _service.ReceivedUserId);
    }

    [TestMethod]
    public async Task PublierShouldReturnCreatedWithTheReview()
    {
        _service.AvisPublie = Avis();

        var result = await CreateController(UserId).Publier(
            VenteId,
            new PublierAvisRequestDto { Rating = 4, Comment = "Bon contact" },
            CancellationToken.None);

        var created = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);
        AssertReviewJson(JsonSerializer.SerializeToElement(created.Value, WebJson));
        Assert.AreEqual((UserId, VenteId, 4, "Bon contact"), _service.ReceivedPublication);
    }

    [TestMethod]
    public async Task SupprimerShouldReturnNoContent()
    {
        var result = await CreateController(UserId).Supprimer(VenteId, CancellationToken.None);

        Assert.IsInstanceOfType<NoContentResult>(result);
        Assert.AreEqual((UserId, VenteId), _service.ReceivedSuppression);
    }

    [TestMethod]
    [DataRow(RegleAvisVente.CommentaireRequis, ApiErrorCodes.AvisCommentRequired)]
    [DataRow(RegleAvisVente.CommentaireTropLong, ApiErrorCodes.AvisCommentTooLong)]
    [DataRow(RegleAvisVente.NoteInvalide, ApiErrorCodes.AvisRatingInvalid)]
    public async Task PublierWithAnInvalidReviewShouldReturnBadRequestWithItsCode(RegleAvisVente regle, string code)
    {
        _service.Exception = new AvisVenteInvalideException(regle, "refusé");

        var result = await CreateController(UserId).Publier(VenteId, new PublierAvisRequestDto(), CancellationToken.None);

        AssertError<BadRequestObjectResult>(result, code);
    }

    [TestMethod]
    public async Task WithoutUserInTheTokenShouldReturnUnauthorizedWithoutCallingTheService()
    {
        var result = await CreateController(userId: null).GetMesAchats(CancellationToken.None);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
        Assert.IsNull(_service.ReceivedUserId);
    }

    [TestMethod]
    public async Task PublierForASaleNotFoundShouldReturnNotFound()
    {
        _service.Exception = new VenteNotFoundException(VenteId);

        var result = await CreateController(UserId).Publier(VenteId, new PublierAvisRequestDto(), CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.VenteNotFound);
    }

    [TestMethod]
    public async Task SupprimerWithoutReviewShouldReturnNotFound()
    {
        _service.Exception = new AvisNotFoundException(VenteId);

        var result = await CreateController(UserId).Supprimer(VenteId, CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.AvisNotFound);
    }

    [TestMethod]
    public async Task PublierASecondReviewShouldReturnConflict()
    {
        _service.Exception = new AvisAlreadyExistsException(VenteId);

        var result = await CreateController(UserId).Publier(VenteId, new PublierAvisRequestDto(), CancellationToken.None);

        AssertError<ConflictObjectResult>(result, ApiErrorCodes.AvisAlreadyExists);
    }

    private static AvisVente Avis() => new() { Id = 5, Note = 4, Commentaire = "Bon contact", DatePublication = Publication };

    private static void AssertReviewJson(JsonElement review)
    {
        Assert.AreEqual(5, review.GetProperty("id").GetInt32());
        Assert.AreEqual(4, review.GetProperty("rating").GetInt32());
        Assert.AreEqual("Bon contact", review.GetProperty("comment").GetString());
        Assert.AreEqual("2026-10-01T09:30:00Z", review.GetProperty("publishedAt").GetString());
    }

    private static void AssertError<TResult>(IActionResult result, string code)
        where TResult : ObjectResult
    {
        Assert.IsInstanceOfType<TResult>(result);
        var erreur = ((TResult)result).Value as ApiError;
        Assert.IsNotNull(erreur);
        Assert.AreEqual(code, erreur.Code);
    }

    private AvisVenteController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new AvisVenteController(_service, NullLogger<AvisVenteController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubAvisVenteService : IAvisVenteService
    {
        public IReadOnlyList<AchatAvis> Achats { get; set; } = [];
        public AvisVente AvisPublie { get; set; } = new();
        public Exception? Exception { get; set; }
        public string? ReceivedUserId { get; private set; }
        public (string, int, int?, string?)? ReceivedPublication { get; private set; }
        public (string, int)? ReceivedSuppression { get; private set; }

        public Task<IReadOnlyList<AchatAvis>> GetMesAchatsAsync(string identityUserId, CancellationToken cancellationToken = default)
        {
            ReceivedUserId = identityUserId;
            return Exception is null ? Task.FromResult(Achats) : Task.FromException<IReadOnlyList<AchatAvis>>(Exception);
        }

        public Task<AvisVente> PublierAsync(
            string identityUserId,
            int venteId,
            int? note,
            string? commentaire,
            CancellationToken cancellationToken = default)
        {
            ReceivedPublication = (identityUserId, venteId, note, commentaire);
            return Exception is null ? Task.FromResult(AvisPublie) : Task.FromException<AvisVente>(Exception);
        }

        public Task SupprimerAsync(string identityUserId, int venteId, CancellationToken cancellationToken = default)
        {
            ReceivedSuppression = (identityUserId, venteId);
            return Exception is null ? Task.CompletedTask : Task.FromException(Exception);
        }
    }
}
