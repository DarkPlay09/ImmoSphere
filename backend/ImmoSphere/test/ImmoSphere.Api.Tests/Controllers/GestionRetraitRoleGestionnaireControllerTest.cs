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

/// <summary>Endpoint DELETE /api/gestion/agence/equipe/{agentId}/gestionnaire (N4 / D1).</summary>
[TestClass]
public sealed class GestionRetraitRoleGestionnaireControllerTest
{
    private const string UserId = "identity-gestionnaire";
    private const int AgentId = 11;
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private StubRetraitService _service = null!;

    [TestInitialize]
    public void Initialize() => _service = new StubRetraitService();

    [TestMethod]
    public async Task NonManagerShouldGetForbidden()
    {
        _service.Erreur = new AgenceManagerRequiredException();
        var result = await CreateController(UserId).DemoteManager(AgentId, CancellationToken.None);

        var obj = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status403Forbidden, obj.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)obj.Value!).Code);
    }

    [TestMethod]
    public async Task TargetInAnotherAgencyShouldGetForbidden()
    {
        _service.Erreur = new AgentAutreAgenceInterditException();
        var result = await CreateController(UserId).DemoteManager(AgentId, CancellationToken.None);

        var obj = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status403Forbidden, obj.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgentNotInAgency, ((ApiError)obj.Value!).Code);
    }

    [TestMethod]
    public async Task LastManagerShouldGetConflictWithAgenceLastManagerCode()
    {
        _service.Erreur = new ConflitEquipeAgenceException(ConflitEquipeAgence.DernierGestionnaire, "Dernier gestionnaire.");
        var result = await CreateController(UserId).DemoteManager(AgentId, CancellationToken.None);

        Assert.IsInstanceOfType<ConflictObjectResult>(result);
        Assert.AreEqual(ApiErrorCodes.AgenceLastManager, ((ApiError)((ConflictObjectResult)result).Value!).Code);
    }

    [TestMethod]
    public async Task SelfDemotionShouldGetConflictWithCannotRemoveSelfCode()
    {
        _service.Erreur = new ConflitEquipeAgenceException(ConflitEquipeAgence.RetraitDeSoiMeme, "Soi-même.");
        var result = await CreateController(UserId).DemoteManager(AgentId, CancellationToken.None);

        Assert.IsInstanceOfType<ConflictObjectResult>(result);
        Assert.AreEqual(ApiErrorCodes.CannotRemoveSelf, ((ApiError)((ConflictObjectResult)result).Value!).Code);
    }

    [TestMethod]
    public async Task SuccessShouldReturnDemotedMemberAsAgentImmobilier()
    {
        var result = await CreateController(UserId).DemoteManager(AgentId, CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.AreEqual(AgentId, json.GetProperty("id").GetInt32());
        Assert.AreEqual("AGENT_IMMOBILIER", json.GetProperty("role").GetString());
    }

    private GestionRetraitRoleGestionnaireController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new GestionRetraitRoleGestionnaireController(
            _service, NullLogger<GestionRetraitRoleGestionnaireController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubRetraitService : IRetraitRoleGestionnaireService
    {
        public Exception? Erreur { get; set; }

        public Task<ResultatRetraitRoleGestionnaire> RetirerRoleAsync(
            string identityUserId,
            int agentId,
            CancellationToken cancellationToken)
        {
            if (Erreur is not null) throw Erreur;
            return Task.FromResult(new ResultatRetraitRoleGestionnaire(
                1,
                new MembreEquipeAgence(
                    agentId, "Julie", "Martin", null, RoleMembreEquipe.AgentImmobilier,
                    new ContactMembreEquipe("julie@example.test", null), 2, StatutMembreEquipe.Actif)));
        }
    }
}
