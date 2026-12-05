using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class GestionEquipeAgenceControllerTest
{
    private const string UserId = "identity-gestionnaire";
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private StubEquipeAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubEquipeAgenceService();
    }

    [TestMethod]
    public async Task AnonymousUserShouldGetUnauthorized()
    {
        var result = await CreateController(null).GetEquipe(null, null, CancellationToken.None);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
        Assert.IsNull(_service.ReceivedUserId);
    }

    [TestMethod]
    public async Task NonManagerShouldGetForbidden()
    {
        _service.Erreur = new AgenceManagerRequiredException();

        var result = await CreateController(UserId).GetEquipe(null, null, CancellationToken.None);

        var objet = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status403Forbidden, objet.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)objet.Value!).Code);
    }

    [TestMethod]
    public async Task ManagerWithoutAgencyShouldGetNotFound()
    {
        _service.Erreur = new AgenceNonRattacheeException();

        var result = await CreateController(UserId).GetEquipe(null, null, CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.AgenceNotFound);
    }

    [TestMethod]
    public async Task UnknownRoleShouldGetBadRequestWithItsCode()
    {
        _service.Erreur = new ProfilAgenceInvalideException(RegleProfilAgence.ValeurInconnue, "Rôle inconnu.");

        var result = await CreateController(UserId).GetEquipe(null, "ADMINISTRATEUR", CancellationToken.None);

        AssertError<BadRequestObjectResult>(result, ApiErrorCodes.AgenceValueUnknown);
    }

    [TestMethod]
    public async Task GetEquipeShouldReturnTheProfessionalContactsAndStableCodes()
    {
        var result = await CreateController(UserId).GetEquipe("renard", "AGENT_IMMOBILIER", CancellationToken.None);

        var membre = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson)[0];
        Assert.AreEqual("Claire", membre.GetProperty("firstName").GetString());
        Assert.AreEqual("AGENT_IMMOBILIER", membre.GetProperty("role").GetString());
        Assert.AreEqual("claire.renard@example.test", membre.GetProperty("email").GetString());
        Assert.AreEqual(4, membre.GetProperty("assignedPropertiesCount").GetInt32());
        Assert.AreEqual("EN_ATTENTE", membre.GetProperty("status").GetString());
        Assert.IsFalse(membre.TryGetProperty("identityUserId", out _));
        Assert.AreEqual((UserId, "renard", "AGENT_IMMOBILIER"), (_service.ReceivedUserId, _service.ReceivedSearch, _service.ReceivedRole));
    }

    private static void AssertError<TResult>(IActionResult result, string code)
        where TResult : ObjectResult
    {
        Assert.IsInstanceOfType<TResult>(result);
        Assert.AreEqual(code, ((ApiError)((TResult)result).Value!).Code);
    }

    private GestionEquipeAgenceController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new GestionEquipeAgenceController(_service, NullLogger<GestionEquipeAgenceController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubEquipeAgenceService : IEquipeAgenceService
    {
        public Exception? Erreur { get; set; }
        public string? ReceivedUserId { get; private set; }
        public string? ReceivedSearch { get; private set; }
        public string? ReceivedRole { get; private set; }

        public Task<IReadOnlyList<MembreEquipeAgence>> ListMembresAsync(
            string identityUserId, string? recherche, string? codeRole, CancellationToken cancellationToken)
        {
            (ReceivedUserId, ReceivedSearch, ReceivedRole) = (identityUserId, recherche, codeRole);
            IReadOnlyList<MembreEquipeAgence> membres =
            [
                new(11, "Claire", "Renard", null, RoleMembreEquipe.AgentImmobilier,
                    new ContactMembreEquipe("claire.renard@example.test", "+32 4 220 58 72"), 4, StatutMembreEquipe.EnAttente),
            ];
            return Erreur is null ? Task.FromResult(membres) : Task.FromException<IReadOnlyList<MembreEquipeAgence>>(Erreur);
        }
    }
}
