using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.AchatsAvis;
using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

/// <summary>Tests des contrôleurs de signalement d'avis (public US 9.3 et agence US 23.2).</summary>
[TestClass]
public sealed class SignalementAvisControllerTest
{
    private const string UserId = "identity-user";
    private const int AvisId = 15;
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private StubSignalementAvisService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubSignalementAvisService();
    }

    [TestMethod]
    public async Task PublicReportWithoutSessionShouldReturnUnauthorized()
    {
        var result = await CreatePublicController(null)
            .Signaler(AvisId, new SignalerAvisRequestDto("SPAM", null), CancellationToken.None);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
    }

    [TestMethod]
    public async Task PublicReportShouldReturnCreatedWithoutReporterIdentity()
    {
        var result = await CreatePublicController(UserId)
            .Signaler(AvisId, new SignalerAvisRequestDto("SPAM", "Lien commercial"), CancellationToken.None);

        var created = result as ObjectResult;
        Assert.IsNotNull(created);
        Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);

        string json = JsonSerializer.Serialize(created.Value, WebJson);
        using var doc = JsonDocument.Parse(json);
        var props = doc.RootElement.EnumerateObject().Select(p => p.Name).ToArray();
        CollectionAssert.AreEqual(
            new[] { "id", "avisId", "motif", "commentaire", "reportedAt", "status" },
            props);
        Assert.AreEqual("EN_ATTENTE", doc.RootElement.GetProperty("status").GetString());
    }

    [TestMethod]
    [DataRow(RegleSignalementAvis.MotifRequis, ApiErrorCodes.ReportReasonRequired)]
    [DataRow(RegleSignalementAvis.MotifInconnu, ApiErrorCodes.ReportReasonInvalid)]
    [DataRow(RegleSignalementAvis.CommentaireTropLong, ApiErrorCodes.ReportCommentTooLong)]
    public async Task PublicReportInvalidInputShouldReturnBadRequestWithStableCode(
        RegleSignalementAvis regle,
        string expectedCode)
    {
        _service.Erreur = new SignalementAvisInvalideException(regle, "Invalide");

        var result = await CreatePublicController(UserId)
            .Signaler(AvisId, new SignalerAvisRequestDto("", null), CancellationToken.None);

        AssertError<BadRequestObjectResult>(result, expectedCode);
    }

    [TestMethod]
    public async Task PublicReportNotFoundShouldReturn404()
    {
        _service.Erreur = new AvisSignalementIntrouvableException(AvisId);

        var result = await CreatePublicController(UserId)
            .Signaler(AvisId, new SignalerAvisRequestDto("SPAM", null), CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.AvisNotFound);
    }

    [TestMethod]
    public async Task PublicReportDuplicateOrOwnReviewShouldReturnConflictWithStableCode()
    {
        _service.Erreur = new AvisDejaSignaleException(AvisId);
        var duplicate = await CreatePublicController(UserId)
            .Signaler(AvisId, new SignalerAvisRequestDto("SPAM", null), CancellationToken.None);
        AssertError<ConflictObjectResult>(duplicate, ApiErrorCodes.AvisAlreadyReported);

        _service.Erreur = new SignalementPropreAvisException(AvisId);
        var own = await CreatePublicController(UserId)
            .Signaler(AvisId, new SignalerAvisRequestDto("SPAM", null), CancellationToken.None);
        AssertError<ConflictObjectResult>(own, ApiErrorCodes.CannotReportOwnReview);
    }

    [TestMethod]
    public async Task AgencyReportShouldHandleAuthManagerNotFoundConflictAndCreated()
    {
        var unauth = await CreateAgencyController(null)
            .Signaler(AvisId, new SignalerAvisRequestDto("SPAM", null), CancellationToken.None);
        AssertError<UnauthorizedObjectResult>(unauth, ApiErrorCodes.AuthenticationRequired);

        _service.Erreur = new AgenceManagerRequiredException();
        var forbidden = (ObjectResult)await CreateAgencyController(UserId)
            .Signaler(AvisId, new SignalerAvisRequestDto("SPAM", null), CancellationToken.None);
        Assert.AreEqual(StatusCodes.Status403Forbidden, forbidden.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)forbidden.Value!).Code);

        _service.Erreur = new AvisSignalementIntrouvableException(AvisId);
        var notFound = await CreateAgencyController(UserId)
            .Signaler(AvisId, new SignalerAvisRequestDto("SPAM", null), CancellationToken.None);
        AssertError<NotFoundObjectResult>(notFound, ApiErrorCodes.AvisNotFound);

        _service.Erreur = new AvisDejaSignaleException(AvisId);
        var conflict = await CreateAgencyController(UserId)
            .Signaler(AvisId, new SignalerAvisRequestDto("SPAM", null), CancellationToken.None);
        AssertError<ConflictObjectResult>(conflict, ApiErrorCodes.AvisAlreadyReported);

        _service.Erreur = null;
        var created = (ObjectResult)await CreateAgencyController(UserId)
            .Signaler(AvisId, new SignalerAvisRequestDto("FALSE_INFORMATION", "Précision"), CancellationToken.None);
        Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);
    }

    [TestMethod]
    public void AuthorReviewDtoShouldNeverExposeAnyReportField()
    {
        var dto = new AvisVenteDto
        {
            Id = 1,
            Rating = 4,
            Comment = "Bien vendu rapidement.",
            PublishedAt = new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc),
        };

        string json = JsonSerializer.Serialize(dto, WebJson);
        Assert.IsFalse(json.Contains("report", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(json.Contains("signal", StringComparison.OrdinalIgnoreCase));
    }

    private SignalementAvisController CreatePublicController(string? identityUserId)
    {
        var controller = new SignalementAvisController(_service, NullLogger<SignalementAvisController>.Instance);
        controller.ControllerContext = CreateContext(identityUserId);
        return controller;
    }

    private GestionSignalementAvisAgenceController CreateAgencyController(string? identityUserId)
    {
        var controller = new GestionSignalementAvisAgenceController(
            _service,
            NullLogger<GestionSignalementAvisAgenceController>.Instance);
        controller.ControllerContext = CreateContext(identityUserId);
        return controller;
    }

    private static ControllerContext CreateContext(string? identityUserId)
    {
        var identity = identityUserId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, identityUserId)], "Bearer");
        return new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } };
    }

    private static void AssertError<TResult>(IActionResult result, string expectedCode)
        where TResult : ObjectResult
    {
        var typed = result as TResult;
        Assert.IsNotNull(typed);
        var error = typed.Value as ApiError;
        Assert.IsNotNull(error);
        Assert.AreEqual(expectedCode, error.Code);
    }

    private sealed class StubSignalementAvisService : ISignalementAvisService
    {
        public Exception? Erreur { get; set; }

        public Task<SignalementAvis> SignalerPublicAsync(
            string identityUserId,
            int avisId,
            string? motif,
            string? commentaire,
            CancellationToken cancellationToken = default) =>
            Repondre(avisId, motif, commentaire);

        public Task<SignalementAvis> SignalerParAgenceAsync(
            string identityUserId,
            int avisId,
            string? motif,
            string? commentaire,
            CancellationToken cancellationToken = default) =>
            Repondre(avisId, motif, commentaire);

        public Task<IReadOnlySet<int>> GetAvisSignalesParUtilisateurAsync(
            string? identityUserId,
            IReadOnlyCollection<int> avisIds,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlySet<int>>(new HashSet<int>());

        private Task<SignalementAvis> Repondre(int avisId, string? motif, string? commentaire)
        {
            if (Erreur is not null)
            {
                return Task.FromException<SignalementAvis>(Erreur);
            }

            return Task.FromResult(new SignalementAvis(
                1,
                avisId,
                motif ?? "SPAM",
                commentaire,
                new DateTime(2026, 12, 5, 19, 0, 0, DateTimeKind.Utc),
                ReferentielSignalementAvis.StatutEnAttente));
        }
    }
}
