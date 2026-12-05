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

/// <summary>Définition d'un agent comme gestionnaire (UC27, US 27.3) : codes HTTP et réponse.</summary>
[TestClass]
public sealed class GestionPromotionGestionnaireControllerTest
{
    private const string UserId = "identity-gestionnaire";
    private const int AgentId = 11;
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private StubPromotionService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubPromotionService();
    }

    [TestMethod]
    public async Task AnonymousUserShouldGetUnauthorized()
    {
        var result = await CreateController(null).PromoteToManager(AgentId, CancellationToken.None);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
        Assert.IsNull(_service.ReceivedUserId);
    }

    [TestMethod]
    public async Task NonManagerShouldGetForbidden()
    {
        _service.Erreur = new AgenceManagerRequiredException();

        var result = await CreateController(UserId).PromoteToManager(AgentId, CancellationToken.None);

        var objet = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status403Forbidden, objet.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)objet.Value!).Code);
    }

    [TestMethod]
    public async Task AgentOutsideTheAgencyShouldGetNotFound()
    {
        _service.Erreur = new AgentNotFoundException();

        var result = await CreateController(UserId).PromoteToManager(AgentId, CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.AgentNotFound);
    }

    [TestMethod]
    public async Task AlreadyManagerShouldGetConflict()
    {
        _service.Erreur = new ConflitEquipeAgenceException(ConflitEquipeAgence.DejaGestionnaire, "Refus.");

        var result = await CreateController(UserId).PromoteToManager(AgentId, CancellationToken.None);

        AssertError<ConflictObjectResult>(result, ApiErrorCodes.AgentAlreadyManager);
    }

    [TestMethod]
    public async Task PromotionShouldReturnTheMemberWithItsNewRoleAndNoAccountId()
    {
        var result = await CreateController(UserId).PromoteToManager(AgentId, CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.AreEqual(AgentId, json.GetProperty("id").GetInt32());
        Assert.AreEqual("AGENT_GESTIONNAIRE", json.GetProperty("role").GetString());
        Assert.IsFalse(json.TryGetProperty("identityUserId", out _));
        Assert.AreEqual(UserId, _service.ReceivedUserId);
        Assert.AreEqual(AgentId, _service.ReceivedAgentId);
    }

    private static void AssertError<TResult>(IActionResult result, string code)
        where TResult : ObjectResult
    {
        Assert.IsInstanceOfType<TResult>(result);
        Assert.AreEqual(code, ((ApiError)((TResult)result).Value!).Code);
    }

    private GestionPromotionGestionnaireController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new GestionPromotionGestionnaireController(_service, NullLogger<GestionPromotionGestionnaireController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubPromotionService : IPromotionGestionnaireService
    {
        public Exception? Erreur { get; set; }
        public string? ReceivedUserId { get; private set; }
        public int? ReceivedAgentId { get; private set; }

        public Task<MembreEquipeAgence> PromouvoirAsync(string identityUserId, int agentId, CancellationToken cancellationToken)
        {
            ReceivedUserId = identityUserId;
            ReceivedAgentId = agentId;
            if (Erreur is not null)
            {
                throw Erreur;
            }

            return Task.FromResult(new MembreEquipeAgence(
                agentId, "Claire", "Renard", null, RoleMembreEquipe.AgentGestionnaire,
                new ContactMembreEquipe("claire@example.test", null), 0, StatutMembreEquipe.Actif));
        }
    }
}
