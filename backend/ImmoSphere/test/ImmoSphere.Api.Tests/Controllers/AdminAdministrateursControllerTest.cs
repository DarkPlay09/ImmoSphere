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

/// <summary>Contrôleurs admin : codes HTTP 401/403/400/404/409 et réponses UC35.</summary>
[TestClass]
public sealed class AdminAdministrateursControllerTest
{
    private const string AdminIdentity = "identity-admin";

    private StubAdminAccesService _accesService = null!;
    private StubAdministrateurService _adminService = null!;

    [TestInitialize]
    public void Initialize()
    {
        _accesService = new StubAdminAccesService();
        _adminService = new StubAdministrateurService();
    }

    [TestMethod]
    public async Task AnonymousShouldGetUnauthorizedOnAdminEndpoints()
    {
        var accesResult = await CreateAccesController(null).GetAcces(CancellationToken.None);
        AssertError<UnauthorizedObjectResult>(accesResult, ApiErrorCodes.AuthenticationRequired);

        var listResult = await CreateAdminController(null).List();
        AssertError<UnauthorizedObjectResult>(listResult, ApiErrorCodes.AuthenticationRequired);
    }

    [TestMethod]
    public async Task NonAdminShouldGetForbiddenWithAdminRequiredCode()
    {
        _accesService.Erreur = new AdminRequiredException();
        var accesResult = await CreateAccesController(AdminIdentity).GetAcces(CancellationToken.None);
        AssertForbidden(accesResult, ApiErrorCodes.AdminRequired);

        _adminService.Erreur = new AdminRequiredException();
        var listResult = await CreateAdminController(AdminIdentity).List();
        AssertForbidden(listResult, ApiErrorCodes.AdminRequired);
    }

    [TestMethod]
    public async Task AdminShouldGetOkOnAccesAndPaginatedList()
    {
        var accesResult = await CreateAccesController(AdminIdentity).GetAcces(CancellationToken.None);
        var okAcces = accesResult as OkObjectResult;
        Assert.IsNotNull(okAcces);
        var accesDto = (AccesAdminResponseDto)okAcces.Value!;
        Assert.AreEqual("Camille", accesDto.Prenom);

        var listResult = await CreateAdminController(AdminIdentity).List("cam", 1, 20, CancellationToken.None);
        var okList = listResult as OkObjectResult;
        Assert.IsNotNull(okList);
        var pageDto = (PageAdministrateursResponseDto)okList.Value!;
        Assert.AreEqual(1, pageDto.TotalCount);
        Assert.IsTrue(pageDto.Items[0].EstUtilisateurCourant);
    }

    [TestMethod]
    public async Task GrantShouldReturnCreatedAndRejectInvalidBody()
    {
        var badResult = await CreateAdminController(AdminIdentity).AttribuerDroits(new AttribuerAdminRequestDto(0));
        AssertError<BadRequestObjectResult>(badResult, ApiErrorCodes.AdminUserNotFound);

        var okResult = await CreateAdminController(AdminIdentity).AttribuerDroits(new AttribuerAdminRequestDto(5));
        var created = okResult as ObjectResult;
        Assert.IsNotNull(created);
        Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);
    }

    [TestMethod]
    public async Task RevokeShouldReturnNoContentWhenAllowed()
    {
        var result = await CreateAdminController(AdminIdentity).RetirerDroits(2, CancellationToken.None);

        Assert.IsInstanceOfType<NoContentResult>(result);
    }

    [TestMethod]
    [DataRow(ConflitAdmin.DejaAdministrateur, ApiErrorCodes.AdminAlreadyExists)]
    [DataRow(ConflitAdmin.RoleProfessionnelExistant, ApiErrorCodes.AccountAlreadyHasRole)]
    [DataRow(ConflitAdmin.DernierAdministrateur, ApiErrorCodes.LastAdminCannotBeRemoved)]
    [DataRow(ConflitAdmin.DejaRetire, ApiErrorCodes.AdminAlreadyRevoked)]
    public async Task ConflictsShouldReturn409WithStableCode(ConflitAdmin conflit, string expectedCode)
    {
        _adminService.Erreur = new ConflitAdminException(conflit, "Conflit");

        var result = await CreateAdminController(AdminIdentity).RetirerDroits(2, CancellationToken.None);

        AssertError<ConflictObjectResult>(result, expectedCode);
    }

    [TestMethod]
    public async Task UnknownUserShouldReturnNotFound()
    {
        _adminService.Erreur = new AdminUserNotFoundException();

        var result = await CreateAdminController(AdminIdentity).RetirerDroits(999, CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.AdminUserNotFound);
    }

    private AdminAccesController CreateAccesController(string? identityUserId)
    {
        var controller = new AdminAccesController(_accesService, NullLogger<AdminAccesController>.Instance);
        AttachUser(controller, identityUserId);
        return controller;
    }

    private AdminAdministrateursController CreateAdminController(string? identityUserId)
    {
        var controller = new AdminAdministrateursController(_adminService, NullLogger<AdminAdministrateursController>.Instance);
        AttachUser(controller, identityUserId);
        return controller;
    }

    private static void AttachUser(ControllerBase controller, string? identityUserId)
    {
        var claims = identityUserId is null ? Array.Empty<Claim>() : [new Claim(JwtRegisteredClaimNames.Sub, identityUserId)];
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, identityUserId is null ? null : "Bearer")),
            },
        };
    }

    private static void AssertForbidden(IActionResult result, string expectedCode)
    {
        var obj = result as ObjectResult;
        Assert.IsNotNull(obj);
        Assert.AreEqual(StatusCodes.Status403Forbidden, obj.StatusCode);
        Assert.AreEqual(expectedCode, ((ApiError)obj.Value!).Code);
    }

    private static void AssertError<TResult>(IActionResult result, string expectedCode) where TResult : ObjectResult
    {
        Assert.IsInstanceOfType<TResult>(result);
        var error = (ApiError)((TResult)result).Value!;
        Assert.AreEqual(expectedCode, error.Code);
    }

    private sealed class StubAdminAccesService : IAdminAccesService
    {
        public Exception? Erreur { get; set; }

        public Task<AccesAdministrateur> ExigerAccesAsync(string identityUserId, CancellationToken cancellationToken)
        {
            if (Erreur is not null) throw Erreur;
            return Task.FromResult(new AccesAdministrateur(1, identityUserId, "Camille", "Moreau", "camille@example.test"));
        }
    }

    private sealed class StubAdministrateurService : IAdministrateurService
    {
        public Exception? Erreur { get; set; }

        public Task<PageAdministrateurs> ListAsync(string identityUserId, string? recherche, int page, int taillePage, CancellationToken cancellationToken)
        {
            if (Erreur is not null) throw Erreur;
            var item = new AdministrateurCompte(1, identityUserId, "Camille", "Moreau", "camille@example.test", null, StatutAdministrateur.Actif);
            return Task.FromResult(new PageAdministrateurs([item], 1, page, taillePage, 1));
        }

        public Task<IReadOnlyList<CandidatAdministrateur>> SearchCandidatsAsync(string identityUserId, string? recherche, int limite, CancellationToken cancellationToken)
        {
            if (Erreur is not null) throw Erreur;
            return Task.FromResult<IReadOnlyList<CandidatAdministrateur>>([]);
        }

        public Task<AdministrateurCompte> AttribuerDroitsAsync(string identityUserId, int utilisateurId, CancellationToken cancellationToken)
        {
            if (Erreur is not null) throw Erreur;
            return Task.FromResult(new AdministrateurCompte(utilisateurId, "id-new", "Emma", "Dubois", "emma@example.test", DateTimeOffset.UtcNow, StatutAdministrateur.Actif));
        }

        public Task RetirerDroitsAsync(string identityUserId, int utilisateurId, CancellationToken cancellationToken)
        {
            if (Erreur is not null) throw Erreur;
            return Task.CompletedTask;
        }
    }
}
