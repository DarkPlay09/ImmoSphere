using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Controllers.Admin;
using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Core.ConditionsUtilisation;
using ImmoSphere.Domain.Core.Faq;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

/// <summary>Contrôleurs des demandes pro (UC 39), de la FAQ (UC 38) et des conditions d'utilisation (UC 36).</summary>
[TestClass]
public sealed class AdminContenusControllersTest
{
    private const string AdminIdentity = "id-admin";
    private const string AgencyType = "agence";
    private const string AgencyReference = "12";
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public async Task AnonymousAndNonAdminShouldGet401And403OnContentEndpoints()
    {
        var requests = new StubDemandesProService();
        var faq = new StubFaqService();
        var terms = new StubConditionsService();

        AssertError<UnauthorizedObjectResult>(await CreateRequestsCtrl(requests, null).List(), ApiErrorCodes.AuthenticationRequired);
        AssertError<UnauthorizedObjectResult>(await CreateFaqCtrl(faq, null).List(), ApiErrorCodes.AuthenticationRequired);
        AssertError<UnauthorizedObjectResult>(await CreateTermsCtrl(terms, null).Get(), ApiErrorCodes.AuthenticationRequired);

        requests.Error = new AdminRequiredException();
        faq.Error = new AdminRequiredException();
        terms.Error = new AdminRequiredException();

        AssertForbidden(await CreateRequestsCtrl(requests, AdminIdentity).List(), ApiErrorCodes.AdminRequired);
        AssertForbidden(await CreateFaqCtrl(faq, AdminIdentity).List(), ApiErrorCodes.AdminRequired);
        AssertForbidden(await CreateTermsCtrl(terms, AdminIdentity).Get(), ApiErrorCodes.AdminRequired);
    }

    [TestMethod]
    public async Task AdminShouldAcceptRequestAndGetRecordedDecision()
    {
        var ctrl = CreateRequestsCtrl(new StubDemandesProService(), AdminIdentity);

        var result = await ctrl.Accepter(AgencyType, AgencyReference) as OkObjectResult;

        Assert.IsNotNull(result);
        Assert.AreEqual("acceptee", (result.Value as DecisionDemandeProDto)?.Statut);
    }

    [TestMethod]
    public async Task AlreadyProcessedRequestShouldReturn409WithRecordedDecision()
    {
        var recorded = new DecisionDemandePro(StatutDemandePro.Refusee, "Dossier incomplet", NowUtc);
        var service = new StubDemandesProService { Error = new DemandeProDejaTraiteeException(recorded) };

        var result = await CreateRequestsCtrl(service, AdminIdentity).Refuser(AgencyType, AgencyReference, new RefusDemandeProRequestDto("Motif"));

        var conflict = result as ConflictObjectResult;
        Assert.IsNotNull(conflict);
        var error = conflict.Value as ApiDemandeProConflictError;
        Assert.IsNotNull(error);
        Assert.AreEqual(ApiErrorCodes.ProRequestAlreadyProcessed, error.Code);
        Assert.AreEqual("Dossier incomplet", error.Decision?.Motif);
    }

    [TestMethod]
    public async Task ContentErrorsShouldBeTranslatedToStableCodes()
    {
        var requests = new StubDemandesProService
        {
            Error = new ContenuAdminInvalideException(RegleContenuAdmin.MotifRefusObligatoire, "Motif"),
        };
        AssertError<BadRequestObjectResult>(
            await CreateRequestsCtrl(requests, AdminIdentity).Refuser(AgencyType, AgencyReference, null),
            ApiErrorCodes.RejectionReasonRequired);

        requests.Error = new ContenuAdminIntrouvableException(RessourceContenuAdmin.Justificatif, "Introuvable");
        AssertError<NotFoundObjectResult>(
            await CreateRequestsCtrl(requests, AdminIdentity).GetJustificatif(AgencyType, AgencyReference, 3),
            ApiErrorCodes.SupportingDocumentNotFound);

        var faq = new StubFaqService
        {
            Error = new ContenuAdminInvalideException(RegleContenuAdmin.TraductionIncomplete, "Incomplète"),
        };
        AssertError<BadRequestObjectResult>(
            await CreateFaqCtrl(faq, AdminIdentity).Create(null),
            ApiErrorCodes.FaqTranslationIncomplete);

        var terms = new StubConditionsService { Error = new BrouillonConditionsAbsentException() };
        AssertError<ConflictObjectResult>(await CreateTermsCtrl(terms, AdminIdentity).Publish(), ApiErrorCodes.TermsNoDraft);
    }

    [TestMethod]
    public async Task FaqControllerShouldReturn201OnCreateAnd204OnDelete()
    {
        var ctrl = CreateFaqCtrl(new StubFaqService(), AdminIdentity);
        var textes = new Dictionary<string, TexteFaqDto?> { ["fr"] = new TexteFaqDto("Question ?", "Réponse.") };

        var created = await ctrl.Create(new QuestionFaqAdminRequestDto(null, textes));
        Assert.AreEqual(StatusCodes.Status201Created, (created as ObjectResult)?.StatusCode);

        Assert.IsInstanceOfType<NoContentResult>(await ctrl.Delete(1));
    }

    [TestMethod]
    public async Task PublicTermsShouldReturn404WhenNothingIsPublishedAndVersionOtherwise()
    {
        var service = new StubConditionsService();
        var ctrl = new ConditionsUtilisationController(service);

        AssertError<NotFoundObjectResult>(await ctrl.Get("fr"), ApiErrorCodes.TermsNotPublished);

        service.Published = new ConditionsUtilisationPubliees("fr", "Texte publié", NowUtc);
        var ok = await ctrl.Get("fr") as OkObjectResult;
        Assert.IsNotNull(ok);
        Assert.AreEqual("Texte publié", (ok.Value as ConditionsPublieesResponseDto)?.Contenu);
    }

    [TestMethod]
    public async Task SupportingDocumentShouldReturnFileWithNoStoreAndNoSniffHeaders()
    {
        var ctrl = CreateRequestsCtrl(new StubDemandesProService(), AdminIdentity);

        var result = await ctrl.GetJustificatif(AgencyType, AgencyReference, 1) as FileContentResult;

        Assert.IsNotNull(result);
        Assert.AreEqual("statuts.pdf", result.FileDownloadName);
        Assert.AreEqual("application/pdf", result.ContentType);
        Assert.AreEqual("no-store", ctrl.Response.Headers.CacheControl.ToString());
        Assert.AreEqual("nosniff", ctrl.Response.Headers.XContentTypeOptions.ToString());
    }

    [TestMethod]
    public async Task DashboardControllerShouldEnforceAccessAndReturnDashboardAndCounters()
    {
        var service = new StubDashboardService();

        AssertError<UnauthorizedObjectResult>(await CreateDashboardCtrl(service, null).GetDashboard(), ApiErrorCodes.AuthenticationRequired);

        service.Error = new AdminRequiredException();
        AssertForbidden(await CreateDashboardCtrl(service, AdminIdentity).GetCounters(), ApiErrorCodes.AdminRequired);

        service.Error = null;
        var ok = await CreateDashboardCtrl(service, AdminIdentity).GetDashboard() as OkObjectResult;
        Assert.IsNotNull(ok);
        Assert.AreEqual(2, (ok.Value as TableauDeBordAdminResponseDto)?.Compteurs.DemandesPro);

        var okCounters = await CreateDashboardCtrl(service, AdminIdentity).GetCounters() as OkObjectResult;
        Assert.IsNotNull(okCounters);
        Assert.AreEqual(2, (okCounters.Value as CompteursAdminDto)?.DemandesPro);
    }

    private static AdminDemandesProController CreateRequestsCtrl(IDemandesProService svc, string? userId)
    {
        var c = new AdminDemandesProController(svc, NullLogger<AdminDemandesProController>.Instance);
        AttachUser(c, userId);
        return c;
    }

    private static AdminFaqController CreateFaqCtrl(IFaqAdminService svc, string? userId)
    {
        var c = new AdminFaqController(svc, NullLogger<AdminFaqController>.Instance);
        AttachUser(c, userId);
        return c;
    }

    private static AdminConditionsUtilisationController CreateTermsCtrl(IConditionsUtilisationService svc, string? userId)
    {
        var c = new AdminConditionsUtilisationController(svc, NullLogger<AdminConditionsUtilisationController>.Instance);
        AttachUser(c, userId);
        return c;
    }

    private static AdminTableauDeBordController CreateDashboardCtrl(ITableauDeBordAdminService svc, string? userId)
    {
        var c = new AdminTableauDeBordController(svc, NullLogger<AdminTableauDeBordController>.Instance);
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

    private sealed class StubDemandesProService : IDemandesProService
    {
        public Exception? Error { get; set; }

        public Task<PageDemandesPro> ListAsync(string id, string? r, string? s, int p, int tp, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new PageDemandesPro([], 0, p, tp, 0, new CompteursDemandesPro(0, 0, 0)));

        public Task<DemandeProDetail> GetDetailAsync(string id, string type, string reference, CancellationToken ct = default) =>
            Error is not null ? throw Error : throw new NotImplementedException();

        public Task<FichierJustificatif> GetJustificatifAsync(string id, string type, string reference, int jid, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new FichierJustificatif("statuts.pdf", "application/pdf", [1, 2, 3]));

        public Task<DecisionDemandePro> AccepterAsync(string id, string type, string reference, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new DecisionDemandePro(StatutDemandePro.Acceptee, null, NowUtc));

        public Task<DecisionDemandePro> RefuserAsync(string id, string type, string reference, string? motif, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new DecisionDemandePro(StatutDemandePro.Refusee, motif, NowUtc));
    }

    private sealed class StubFaqService : IFaqAdminService
    {
        public Exception? Error { get; set; }

        public Task<PageQuestionsFaqAdmin> ListAsync(string id, string? r, string? c, int p, int tp, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new PageQuestionsFaqAdmin([], 0, p, tp, 0, []));

        public Task<QuestionFaqAdmin> CreerAsync(string id, string? c, IReadOnlyDictionary<string, TexteFaq?>? t, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(Question());

        public Task<QuestionFaqAdmin> ModifierAsync(string id, int qid, string? c, IReadOnlyDictionary<string, TexteFaq?>? t, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(Question());

        public Task SupprimerAsync(string id, int qid, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.CompletedTask;

        private static QuestionFaqAdmin Question() =>
            new(1, null, new Dictionary<string, TexteFaq> { ["fr"] = new("Question ?", "Réponse.") });
    }

    private sealed class StubConditionsService : IConditionsUtilisationService
    {
        public Exception? Error { get; set; }
        public ConditionsUtilisationPubliees? Published { get; set; }

        public Task<ConditionsUtilisationPubliees?> GetPublieesAsync(string? langue, CancellationToken ct = default) =>
            Task.FromResult(Published);

        public Task<EtatConditionsUtilisation> GetEtatAsync(string id, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new EtatConditionsUtilisation(null, null));

        public Task<VersionConditionsUtilisation> EnregistrerBrouillonAsync(
            string id,
            IReadOnlyDictionary<string, string?>? contenus,
            CancellationToken ct = default) =>
            Error is not null ? throw Error : throw new NotImplementedException();

        public Task<VersionConditionsUtilisation> PublierAsync(string id, CancellationToken ct = default) =>
            Error is not null ? throw Error : throw new NotImplementedException();
    }

    private sealed class StubDashboardService : ITableauDeBordAdminService
    {
        public Exception? Error { get; set; }

        public Task<TableauDeBordAdmin> GetAsync(string id, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new TableauDeBordAdmin(new CompteursAdmin(2, 1, 3, 1), [], []));

        public Task<CompteursAdmin> GetCompteursAsync(string id, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(new CompteursAdmin(2, 1, 3, 1));
    }
}
