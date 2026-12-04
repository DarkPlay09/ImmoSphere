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
public sealed class GestionAgenceControllerTest
{
    private const string UserId = "identity-gestionnaire";
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private StubGestionAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubGestionAgenceService();
    }

    [TestMethod]
    public async Task AnonymousUserShouldGetUnauthorized()
    {
        var result = await CreateController(null).GetProfil(CancellationToken.None);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
    }

    [TestMethod]
    public async Task NonManagerShouldGetForbidden()
    {
        _service.Erreur = new AgenceManagerRequiredException();

        var result = await CreateController(UserId).GetProfil(CancellationToken.None);

        var objet = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status403Forbidden, objet.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)objet.Value!).Code);
    }

    [TestMethod]
    public async Task ManagerWithoutAgencyShouldGetNotFound()
    {
        _service.Erreur = new AgenceNonRattacheeException();

        var result = await CreateController(UserId).GetProfil(CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.AgenceNotFound);
    }

    [TestMethod]
    public async Task GetProfilShouldReturnTheProfileWithReadOnlyIdentifiers()
    {
        var result = await CreateController(UserId).GetProfil(CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.AreEqual("Immo Meuse", json.GetProperty("name").GetString());
        Assert.AreEqual("BE 0824.512.908", json.GetProperty("bce").GetString());
        Assert.AreEqual("IPI 508.214", json.GetProperty("ipiNumber").GetString());
        Assert.AreEqual("VENTE", json.GetProperty("services")[0].GetString());
        Assert.AreEqual(UserId, _service.ReceivedUserId);
    }

    [TestMethod]
    public async Task InvalidEmailShouldGetBadRequestWithItsCode()
    {
        _service.Erreur = new ProfilAgenceInvalideException(RegleProfilAgence.EmailInvalide, "E-mail invalide.");

        var result = await CreateController(UserId).UpdateProfil(
            new ProfilAgenceRequestDto { Name = "Immo Meuse", Email = "pas-un-mail" },
            CancellationToken.None);

        AssertError<BadRequestObjectResult>(result, ApiErrorCodes.AgenceEmailInvalid);
    }

    private static void AssertError<TResult>(IActionResult result, string code)
        where TResult : ObjectResult
    {
        Assert.IsInstanceOfType<TResult>(result);
        Assert.AreEqual(code, ((ApiError)((TResult)result).Value!).Code);
    }

    private GestionAgenceController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new GestionAgenceController(_service, new ConfigurationAnnonces(), NullLogger<GestionAgenceController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubGestionAgenceService : IGestionAgenceService
    {
        public Exception? Erreur { get; set; }
        public string? ReceivedUserId { get; private set; }

        public Task<ProfilGestionAgence> GetProfilAsync(string identityUserId, CancellationToken cancellationToken) =>
            Repondre(identityUserId);

        public Task<ProfilGestionAgence> UpdateProfilAsync(
            string identityUserId, ModificationProfilAgence modification, CancellationToken cancellationToken) =>
            Repondre(identityUserId);

        public Task<ProfilGestionAgence> ReplaceLogoAsync(
            string identityUserId, ReadOnlyMemory<byte> contenu, string contentType, CancellationToken cancellationToken) =>
            Repondre(identityUserId);

        public Task<ProfilGestionAgence> DeleteLogoAsync(string identityUserId, CancellationToken cancellationToken) =>
            Repondre(identityUserId);

        private Task<ProfilGestionAgence> Repondre(string identityUserId)
        {
            ReceivedUserId = identityUserId;
            return Erreur is null
                ? Task.FromResult(new ProfilGestionAgence
                {
                    Id = 1,
                    Nom = "Immo Meuse",
                    Bce = "BE 0824.512.908",
                    NumeroIpi = "IPI 508.214",
                    Services = ["VENTE"],
                })
                : Task.FromException<ProfilGestionAgence>(Erreur);
        }
    }
}
