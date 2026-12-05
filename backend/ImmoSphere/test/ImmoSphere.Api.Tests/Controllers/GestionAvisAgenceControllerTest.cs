using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class GestionAvisAgenceControllerTest
{
    private const string UserId = "identity-gestionnaire";
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);
    private static readonly AvisQuery PageParDefaut = new();

    private StubAvisGestionAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubAvisGestionAgenceService();
    }

    [TestMethod]
    public async Task AnonymousUserShouldGetUnauthorized()
    {
        var result = await CreateController(null).GetAvis(null, null, PageParDefaut, CancellationToken.None);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
        Assert.IsNull(_service.ReceivedUserId);
    }

    [TestMethod]
    public async Task NonManagerShouldGetForbidden()
    {
        _service.Erreur = new AgenceManagerRequiredException();

        var result = await CreateController(UserId).GetAvis(null, null, PageParDefaut, CancellationToken.None);

        var objet = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status403Forbidden, objet.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)objet.Value!).Code);
    }

    [TestMethod]
    public async Task ManagerWithoutAgencyShouldGetNotFound()
    {
        _service.Erreur = new AgenceNonRattacheeException();

        var result = await CreateController(UserId).GetAvis(null, null, PageParDefaut, CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.AgenceNotFound);
    }

    [TestMethod]
    public async Task NonNumericPageShouldGetBadRequestWithoutCallingTheService()
    {
        var result = await CreateController(UserId).GetAvis(null, null, new AvisQuery { Page = "deux" }, CancellationToken.None);

        AssertError<BadRequestObjectResult>(result, ApiErrorCodes.InvalidPage);
        Assert.IsNull(_service.ReceivedUserId);
    }

    [TestMethod]
    public async Task PageSizeRefusedByTheServiceShouldGetBadRequest()
    {
        _service.Erreur = new PaginationAvisInvalideException(ParametrePaginationAvis.TaillePage, "Trop grand.");

        var result = await CreateController(UserId).GetAvis(null, null, new AvisQuery { PageSize = "500" }, CancellationToken.None);

        AssertError<BadRequestObjectResult>(result, ApiErrorCodes.InvalidPageSize);
    }

    [TestMethod]
    public async Task UnknownStatusShouldGetBadRequestWithStableCode()
    {
        _service.Erreur = new ProfilAgenceInvalideException(RegleProfilAgence.ValeurInconnue, "Inconnu.");

        var result = await CreateController(UserId).GetAvis(null, "inconnu", PageParDefaut, CancellationToken.None);

        AssertError<BadRequestObjectResult>(result, ApiErrorCodes.AgenceValueUnknown);
    }

    [TestMethod]
    public async Task GetAvisShouldReturnSummaryEngagementReplyAndSaleBadge()
    {
        var result = await CreateController(UserId).GetAvis("meuse", "avec_reponse", new AvisQuery { Page = "2", PageSize = "5" }, CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.AreEqual(4.7, json.GetProperty("averageRating").GetDouble());
        Assert.AreEqual(5, json.GetProperty("ratingDistribution").GetArrayLength());
        Assert.AreEqual(6, json.GetProperty("answeredCount").GetInt32());
        Assert.AreEqual(3, json.GetProperty("unansweredCount").GetInt32());
        Assert.AreEqual(67, json.GetProperty("responseRate").GetInt32());
        Assert.AreEqual(8, json.GetProperty("resultCount").GetInt32());

        var avec = json.GetProperty("reviews")[0];
        Assert.AreEqual("Marie D.", avec.GetProperty("authorName").GetString());
        Assert.AreEqual("APPARTEMENT", avec.GetProperty("sale").GetProperty("propertyType").GetString());
        Assert.AreEqual("Liège", avec.GetProperty("sale").GetProperty("locality").GetString());
        Assert.AreEqual("Merci Marie !", avec.GetProperty("reply").GetProperty("text").GetString());
        Assert.AreEqual("Immo Meuse", avec.GetProperty("reply").GetProperty("authorName").GetString());
        Assert.AreEqual(JsonValueKind.Null, json.GetProperty("reviews")[1].GetProperty("reply").ValueKind);
        Assert.AreEqual((UserId, "meuse", "avec_reponse", 2, 5),
            (_service.ReceivedUserId, _service.ReceivedSearch, _service.ReceivedStatus, _service.ReceivedPage, _service.ReceivedPageSize));
    }

    [TestMethod]
    public async Task PostReplyShouldReturnOkForManager()
    {
        var result = await CreateController(UserId).PublierReponse(3, new ReponseAvisRequestDto { Texte = "Merci !" }, CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.AreEqual("Merci !", json.GetProperty("text").GetString());
        Assert.AreEqual("Immo Meuse", json.GetProperty("authorName").GetString());
    }

    [TestMethod]
    public async Task PostReplyAnonymousShouldGetUnauthorized()
    {
        var result = await CreateController(null).PublierReponse(3, new ReponseAvisRequestDto { Texte = "Merci !" }, CancellationToken.None);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
    }

    [TestMethod]
    public async Task PostReplyNonManagerShouldGetForbidden()
    {
        _service.Erreur = new AgenceManagerRequiredException();

        var result = await CreateController(UserId).PublierReponse(3, new ReponseAvisRequestDto { Texte = "Merci !" }, CancellationToken.None);

        var objet = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status403Forbidden, objet.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)objet.Value!).Code);
    }

    [TestMethod]
    public async Task PostReplyInvalidTextShouldGetBadRequest()
    {
        _service.Erreur = new ReponseAvisInvalideException(RegleReponseAvis.TexteTropLong, "Trop long.");

        var result = await CreateController(UserId).PublierReponse(3, new ReponseAvisRequestDto { Texte = "x" }, CancellationToken.None);

        AssertError<BadRequestObjectResult>(result, ApiErrorCodes.AgenceTextTooLong);
    }

    [TestMethod]
    public async Task PostReplyMissingReviewShouldGetNotFound()
    {
        _service.Erreur = new AvisAgenceIntrouvableException(99);

        var result = await CreateController(UserId).PublierReponse(99, new ReponseAvisRequestDto { Texte = "Merci !" }, CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.AvisNotFound);
    }

    [TestMethod]
    public async Task PostReplyAlreadyAnsweredShouldGetConflict()
    {
        _service.Erreur = new AvisDejaReponduException(3);

        var result = await CreateController(UserId).PublierReponse(3, new ReponseAvisRequestDto { Texte = "Merci !" }, CancellationToken.None);

        AssertError<ConflictObjectResult>(result, ApiErrorCodes.AvisAlreadyAnswered);
    }

    [TestMethod]
    public async Task PutReplyShouldReturnOkAndNotFoundWhenNoReplyExists()
    {
        var ok = await CreateController(UserId).ModifierReponse(3, new ReponseAvisRequestDto { Texte = "Modifiée." }, CancellationToken.None);
        var json = JsonSerializer.SerializeToElement(((OkObjectResult)ok).Value, WebJson);
        Assert.AreEqual("Modifiée.", json.GetProperty("text").GetString());
        Assert.AreNotEqual(JsonValueKind.Null, json.GetProperty("updatedAt").ValueKind);

        _service.Erreur = new ReponseAvisIntrouvableException(3);
        var notFound = await CreateController(UserId).ModifierReponse(3, new ReponseAvisRequestDto { Texte = "Modifiée." }, CancellationToken.None);
        AssertError<NotFoundObjectResult>(notFound, ApiErrorCodes.AvisReplyNotFound);
    }

    private static void AssertError<TResult>(IActionResult result, string code)
        where TResult : ObjectResult
    {
        Assert.IsInstanceOfType<TResult>(result);
        Assert.AreEqual(code, ((ApiError)((TResult)result).Value!).Code);
    }

    private GestionAvisAgenceController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new GestionAvisAgenceController(_service, NullLogger<GestionAvisAgenceController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubAvisGestionAgenceService : IAvisGestionAgenceService
    {
        public Exception? Erreur { get; set; }
        public string? ReceivedUserId { get; private set; }
        public string? ReceivedSearch { get; private set; }
        public string? ReceivedStatus { get; private set; }
        public int ReceivedPage { get; private set; }
        public int ReceivedPageSize { get; private set; }

        public Task<PageAvisGestionAgence> GetAvisAsync(
            string identityUserId, string? recherche, string? statut, int page, int taillePage, CancellationToken cancellationToken)
        {
            (ReceivedUserId, ReceivedSearch, ReceivedStatus, ReceivedPage, ReceivedPageSize) =
                (identityUserId, recherche, statut, page, taillePage);
            if (Erreur is not null)
            {
                return Task.FromException<PageAvisGestionAgence>(Erreur);
            }

            var resultat = new PageAvisGestionAgence
            {
                Resume = new ResumeAvis
                {
                    NoteMoyenne = 4.7,
                    NombreAvis = 9,
                    Repartition = [new(5, 7), new(4, 1), new(3, 1), new(2, 0), new(1, 0)],
                },
                Engagement = EngagementAvis.Calculer(9, 6),
                Page = page,
                TaillePage = taillePage,
                NombreResultats = 8,
                Avis =
                [
                    new(new AvisAgence { Id = 3, NomAuteur = "Marie D.", Note = 5, Commentaire = "Parfait." },
                        new BienVenduAvis("APPARTEMENT", "Liège"),
                        new ReponseAvis("Merci Marie !", "Immo Meuse", new DateTime(2026, 9, 28, 10, 0, 0, DateTimeKind.Utc), null)),
                    new(new AvisAgence { Id = 2, NomAuteur = "John D.", Note = 4, Commentaire = "Bien." }, null, null),
                ],
            };
            return Task.FromResult(resultat);
        }

        public Task<ReponseAvis> PublierReponseAsync(string identityUserId, int avisId, string? texte, CancellationToken cancellationToken)
        {
            if (Erreur is not null)
            {
                return Task.FromException<ReponseAvis>(Erreur);
            }

            return Task.FromResult(new ReponseAvis(texte ?? string.Empty, "Immo Meuse", new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc), null));
        }

        public Task<ReponseAvis> ModifierReponseAsync(string identityUserId, int avisId, string? texte, CancellationToken cancellationToken)
        {
            if (Erreur is not null)
            {
                return Task.FromException<ReponseAvis>(Erreur);
            }

            return Task.FromResult(new ReponseAvis(
                texte ?? string.Empty,
                "Immo Meuse",
                new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc)));
        }
    }
}
