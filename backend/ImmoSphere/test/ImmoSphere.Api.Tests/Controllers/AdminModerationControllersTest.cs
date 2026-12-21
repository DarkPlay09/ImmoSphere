using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ImmoSphere.Api.Controllers.Admin;
using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Api.Middlewares;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

/// <summary>Contrôleurs de modération (UC 32, 33, 34) et middleware de blocage des comptes suspendus.</summary>
[TestClass]
public sealed class AdminModerationControllersTest
{
    private const string AdminIdentity = "id-admin";
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public async Task AnonymousAndNonAdminShouldGet401And403OnModerationEndpoints()
    {
        var usersSvc = new StubUsersService();
        var listingsSvc = new StubListingsService();
        var reviewsSvc = new StubReviewsService();

        AssertError<UnauthorizedObjectResult>(await CreateUsersCtrl(usersSvc, null).List(), ApiErrorCodes.AuthenticationRequired);
        AssertError<UnauthorizedObjectResult>(await CreateListingsCtrl(listingsSvc, null).List(), ApiErrorCodes.AuthenticationRequired);
        AssertError<UnauthorizedObjectResult>(await CreateReviewsCtrl(reviewsSvc, null).List(), ApiErrorCodes.AuthenticationRequired);

        usersSvc.Error = new AdminRequiredException();
        listingsSvc.Error = new AdminRequiredException();
        reviewsSvc.Error = new AdminRequiredException();

        AssertForbidden(await CreateUsersCtrl(usersSvc, AdminIdentity).List(), ApiErrorCodes.AdminRequired);
        AssertForbidden(await CreateListingsCtrl(listingsSvc, AdminIdentity).List(), ApiErrorCodes.AdminRequired);
        AssertForbidden(await CreateReviewsCtrl(reviewsSvc, AdminIdentity).List(), ApiErrorCodes.AdminRequired);
    }

    [TestMethod]
    public async Task UsersControllerShouldReturn201OnWarn200OnSuspend204OnReactivateAnd409OnAdminTarget()
    {
        var svc = new StubUsersService();
        var ctrl = CreateUsersCtrl(svc, AdminIdentity);

        var warnRes = await ctrl.Avertir(5, new AvertirUtilisateurRequestDto("Attention"));
        Assert.AreEqual(StatusCodes.Status201Created, (warnRes as ObjectResult)?.StatusCode);

        var suspRes = await ctrl.Suspendre(5, new SuspendreUtilisateurRequestDto("TEMPORAIRE", 7, "Spam"));
        Assert.IsInstanceOfType<OkObjectResult>(suspRes);

        var reactRes = await ctrl.Reactiver(5);
        Assert.IsInstanceOfType<NoContentResult>(reactRes);

        svc.Error = new ModerationConflitException(ConflitModeration.ModerationAdminInterdite, "Admin interdit");
        var conflict = await ctrl.Suspendre(1, new SuspendreUtilisateurRequestDto("DEFINITIVE", null, "Test"));
        AssertError<ConflictObjectResult>(conflict, ApiErrorCodes.CannotModerateAdmin);
    }

    [TestMethod]
    public async Task ListingsAndReviewsConflictShouldIncludeRecordedDecision()
    {
        var decision = new DecisionModeration("Déjà traité par un autre admin", NowUtc);

        var listingsSvc = new StubListingsService
        {
            Error = new ModerationConflitException(ConflitModeration.AnnonceDejaRetiree, "Déjà retirée", decision),
        };
        var listingRes = await CreateListingsCtrl(listingsSvc, AdminIdentity).Retirer(10, new MotifModerationRequestDto("Motif"));
        var listingConflict = listingRes as ConflictObjectResult;
        Assert.IsNotNull(listingConflict);
        var listingErr = listingConflict.Value as ApiModerationConflictError;
        Assert.IsNotNull(listingErr);
        Assert.AreEqual(ApiErrorCodes.ListingAlreadyRemoved, listingErr.Code);
        Assert.AreEqual("Déjà traité par un autre admin", listingErr.Decision?.Motif);

        var reviewsSvc = new StubReviewsService
        {
            Error = new ModerationConflitException(ConflitModeration.AvisDejaSupprime, "Déjà supprimé", decision),
        };
        var reviewRes = await CreateReviewsCtrl(reviewsSvc, AdminIdentity).Supprimer(20, new MotifModerationRequestDto("Motif"));
        var reviewConflict = reviewRes as ConflictObjectResult;
        Assert.IsNotNull(reviewConflict);
        var reviewErr = reviewConflict.Value as ApiModerationConflictError;
        Assert.IsNotNull(reviewErr);
        Assert.AreEqual(ApiErrorCodes.ReviewAlreadyDeleted, reviewErr.Code);
        Assert.AreEqual("Déjà traité par un autre admin", reviewErr.Decision?.Motif);
    }

    [TestMethod]
    public async Task SuspensionMiddlewareShouldBlockSuspendedAuthenticatedRequestButAllowLogout()
    {
        bool nextCalled = false;
        var middleware = new VerificationSuspensionMiddleware(
            _ => { nextCalled = true; return Task.CompletedTask; },
            NullLogger<VerificationSuspensionMiddleware>.Instance);

        var repo = new StubSuspensionVerificationRepo
        {
            Active = new SuspensionActive(1, TypeSuspension.Definitive, "Fraude", NowUtc.AddDays(-1), null),
        };
        var clock = new FixedClock(NowUtc);

        // Requête protégée bloquée en 403 ACCOUNT_SUSPENDED.
        var blockedCtx = CreateAuthenticatedHttpContext("/api/biens/mes-brouillons");
        await middleware.InvokeAsync(blockedCtx, repo, clock);
        Assert.IsFalse(nextCalled);
        Assert.AreEqual(StatusCodes.Status403Forbidden, blockedCtx.Response.StatusCode);

        // Déconnexion autorisée même si suspendu.
        var logoutCtx = CreateAuthenticatedHttpContext("/api/auth/logout");
        await middleware.InvokeAsync(logoutCtx, repo, clock);
        Assert.IsTrue(nextCalled);
    }

    private static HttpContext CreateAuthenticatedHttpContext(string path)
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Path = path;
        ctx.Response.Body = new MemoryStream();
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, "id-user")], "Bearer"));
        return ctx;
    }

    private static AdminUtilisateursController CreateUsersCtrl(IModerationUtilisateursService svc, string? userId)
    {
        var c = new AdminUtilisateursController(svc, NullLogger<AdminUtilisateursController>.Instance);
        AttachUser(c, userId);
        return c;
    }

    private static AdminAnnoncesSignaleesController CreateListingsCtrl(IModerationAnnoncesService svc, string? userId)
    {
        var c = new AdminAnnoncesSignaleesController(svc, NullLogger<AdminAnnoncesSignaleesController>.Instance);
        AttachUser(c, userId);
        return c;
    }

    private static AdminAvisSignalesController CreateReviewsCtrl(IModerationAvisService svc, string? userId)
    {
        var c = new AdminAvisSignalesController(svc, NullLogger<AdminAvisSignalesController>.Instance);
        AttachUser(c, userId);
        return c;
    }

    private static void AttachUser(ControllerBase controller, string? identityUserId)
    {
        var identity = identityUserId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, identityUserId)], "Bearer");
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } };
    }

    private static void AssertError<TResult>(IActionResult result, string expectedCode) where TResult : ObjectResult
    {
        var typed = result as TResult;
        Assert.IsNotNull(typed, $"Attendu {typeof(TResult).Name}, reçu {result.GetType().Name}.");
        var err = typed.Value as ApiError;
        Assert.IsNotNull(err);
        Assert.AreEqual(expectedCode, err.Code);
    }

    private static void AssertForbidden(IActionResult result, string expectedCode)
    {
        var obj = result as ObjectResult;
        Assert.IsNotNull(obj);
        Assert.AreEqual(StatusCodes.Status403Forbidden, obj.StatusCode);
        Assert.AreEqual(expectedCode, (obj.Value as ApiError)?.Code);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class StubSuspensionVerificationRepo : IVerificationSuspensionRepository
    {
        public SuspensionActive? Active { get; set; }
        public Task<SuspensionActive?> GetActiveByEmailAsync(string email, DateTimeOffset nowUtc, CancellationToken ct = default) => Task.FromResult(Active);
        public Task<SuspensionActive?> GetActiveByIdentityUserIdAsync(string id, DateTimeOffset nowUtc, CancellationToken ct = default) => Task.FromResult(Active);
    }

    private sealed class StubUsersService : IModerationUtilisateursService
    {
        public Exception? Error { get; set; }
        public Task<PageUtilisateursAdmin> ListAsync(string id, string? r, string? s, string? sig, string? t, string? tri, int p, int tp, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new PageUtilisateursAdmin([], 0, p, tp, 1, new CompteursUtilisateursAdmin(0, 0, 0, 0)));
        public Task<UtilisateurAdminDetail> GetDetailAsync(string id, int uid, CancellationToken ct = default) =>
            Error is not null ? throw Error : throw new NotImplementedException();
        public Task<AvertissementUtilisateur> AvertirAsync(string id, int uid, string? m, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new AvertissementUtilisateur(1, m ?? "", NowUtc));
        public Task<SuspensionActive> SuspendreAsync(string id, int uid, string? t, int? d, string? m, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new SuspensionActive(1, TypeSuspension.Temporaire, m ?? "", NowUtc, NowUtc.AddDays(7)));
        public Task ReactiverAsync(string id, int uid, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.CompletedTask;
    }

    private sealed class StubListingsService : IModerationAnnoncesService
    {
        public Exception? Error { get; set; }
        public Task<PageAnnoncesSignalees> ListAsync(string id, string? r, string? s, int p, int tp, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new PageAnnoncesSignalees([], 0, p, tp, 1, new CompteursAnnoncesSignalees(0, 0)));
        public Task<AnnonceSignaleeDetail> GetDetailAsync(string id, int bid, CancellationToken ct = default) =>
            Error is not null ? throw Error : throw new NotImplementedException();
        public Task<DecisionModeration> RetirerAnnonceAsync(string id, int bid, string? m, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new DecisionModeration(m ?? "", NowUtc));
        public Task<ResultatRetraitAnnonceAdmin> RetirerAnnonceSansSignalementAsync(string id, int bid, string? m, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new ResultatRetraitAnnonceAdmin(1, bid, null, new DecisionModeration(m ?? "", NowUtc)));
    }

    private sealed class StubReviewsService : IModerationAvisService
    {
        public Exception? Error { get; set; }
        public Task<PageAvisSignales> ListAsync(string id, string? r, string? s, int p, int tp, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new PageAvisSignales([], 0, p, tp, 1, new CompteursAvisSignales(0, 0)));
        public Task<AvisSignaleDetail> GetDetailAsync(string id, int aid, CancellationToken ct = default) =>
            Error is not null ? throw Error : throw new NotImplementedException();
        public Task<ResultatSuppressionAvis> SupprimerAvisAsync(string id, int aid, string? m, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new ResultatSuppressionAvis(aid, new DecisionModeration(m ?? "", NowUtc), 4.5, 2));
    }
}
