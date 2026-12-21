using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ImmoSphere.Api.Controllers.Admin;
using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

/// <summary>Contrôleur « Toutes les annonces » et suppression directe par l'administrateur (KAN-450).</summary>
[TestClass]
public sealed class AdminAnnoncesControllerTest
{
    private const string AdminIdentity = "id-admin";
    private const string AgentIdentity = "id-agent";
    private const string ClientIdentity = "id-client";
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public async Task AnonymousShouldReceive401OnListAndDelete()
    {
        var controller = CreateController(new StubService(), identityUserId: null);

        AssertError<UnauthorizedObjectResult>(await controller.List(), ApiErrorCodes.AuthenticationRequired);
        AssertError<UnauthorizedObjectResult>(await controller.Supprimer(12), ApiErrorCodes.AuthenticationRequired);
    }

    [TestMethod]
    public async Task NonAdminAndAgentShouldReceive403OnListAndDelete()
    {
        var service = new StubService { Error = new AdminRequiredException() };

        var clientController = CreateController(service, ClientIdentity);
        AssertForbidden(await clientController.List(), ApiErrorCodes.AdminRequired);
        AssertForbidden(await clientController.Supprimer(12), ApiErrorCodes.AdminRequired);

        var agentController = CreateController(service, AgentIdentity);
        AssertForbidden(await agentController.List(), ApiErrorCodes.AdminRequired);
        AssertForbidden(await agentController.Supprimer(12), ApiErrorCodes.AdminRequired);
    }

    [TestMethod]
    public async Task AdminShouldListAllListingsWithFiltersAndDeleteWithoutPriorReport()
    {
        var service = new StubService
        {
            PageResult = new PageAnnoncesAdmin(
                [
                    new AnnonceAdminResume(
                        12,
                        "AN-0012",
                        "Villa mosane",
                        "Namur",
                        "5000",
                        "/uploads/villa.webp",
                        450000m,
                        "Immo Mosane",
                        7,
                        "Immo Mosane",
                        TypeAnnonceurModeration.Agence,
                        ReglesAnnoncesAdmin.CodeEtatPubliee,
                        NowUtc,
                        0),
                ],
                1,
                1,
                10,
                1,
                [new OptionAgenceAdmin(7, "Immo Mosane")]),
        };
        var controller = CreateController(service, AdminIdentity);

        var listResult = await controller.List("villa", "publiee", 7, "non_signalees", 1, 10) as OkObjectResult;
        Assert.IsNotNull(listResult);
        var pageDto = listResult.Value as PageAnnoncesAdminResponseDto;
        Assert.IsNotNull(pageDto);
        Assert.AreEqual(1, pageDto.Items.Count);
        Assert.AreEqual("AN-0012", pageDto.Items[0].Reference);
        Assert.AreEqual(0, pageDto.Items[0].NombreSignalements);
        Assert.AreEqual(1, pageDto.Agences.Count);

        var deleteResult = await controller.Supprimer(12, null) as OkObjectResult;
        Assert.IsNotNull(deleteResult);
        var decision = deleteResult.Value as DecisionModerationDto;
        Assert.IsNotNull(decision);
        Assert.AreEqual(ReglesAnnoncesAdmin.MotifSuppressionDirecte, decision.Motif);
    }

    [TestMethod]
    public async Task DeletingMissingOrAlreadyRemovedListingShouldReturn404()
    {
        var service = new StubService
        {
            Error = new ModerationNotFoundException(RessourceModeration.Annonce, "Annonce introuvable."),
        };
        var controller = CreateController(service, AdminIdentity);

        AssertError<NotFoundObjectResult>(await controller.Supprimer(999), ApiErrorCodes.ListingNotFound);
    }

    private static AdminAnnoncesController CreateController(IAnnoncesAdminService service, string? identityUserId)
    {
        var controller = new AdminAnnoncesController(service, NullLogger<AdminAnnoncesController>.Instance);
        var identity = identityUserId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, identityUserId)], "Bearer");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
        };
        return controller;
    }

    private static void AssertError<TResult>(IActionResult result, string expectedCode) where TResult : ObjectResult
    {
        var typed = result as TResult;
        Assert.IsNotNull(typed, $"Attendu {typeof(TResult).Name}, reçu {result.GetType().Name}.");
        Assert.AreEqual(expectedCode, (typed.Value as ApiError)?.Code);
    }

    private static void AssertForbidden(IActionResult result, string expectedCode)
    {
        var obj = result as ObjectResult;
        Assert.IsNotNull(obj);
        Assert.AreEqual(StatusCodes.Status403Forbidden, obj.StatusCode);
        Assert.AreEqual(expectedCode, (obj.Value as ApiError)?.Code);
    }

    private sealed class StubService : IAnnoncesAdminService
    {
        public Exception? Error { get; set; }
        public PageAnnoncesAdmin PageResult { get; set; } = new([], 0, 1, 10, 1, []);

        public Task<PageAnnoncesAdmin> ListAsync(string id, FiltresAnnoncesAdmin filtres, CancellationToken ct = default) =>
            Error is not null ? throw Error : Task.FromResult(PageResult);

        public Task<DecisionModeration> SupprimerAnnonceAsync(string id, int bienId, string? motif, CancellationToken ct = default) =>
            Error is not null
                ? throw Error
                : Task.FromResult(new DecisionModeration(motif ?? ReglesAnnoncesAdmin.MotifSuppressionDirecte, NowUtc));
    }
}
