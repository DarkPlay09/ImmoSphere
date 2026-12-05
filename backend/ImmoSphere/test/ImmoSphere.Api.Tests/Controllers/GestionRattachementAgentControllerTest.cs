using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class GestionRattachementAgentControllerTest
{
    private const string UserId = "identity-gestionnaire";
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private StubRattachementAgentService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubRattachementAgentService();
    }

    [TestMethod]
    public async Task AnonymousUserShouldGetUnauthorized()
    {
        var result = await CreateController(null).GetCandidat("a@example.test", CancellationToken.None);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
    }

    [TestMethod]
    public async Task NonManagerShouldGetForbidden()
    {
        _service.Erreur = new AgenceManagerRequiredException();

        var result = await CreateController(UserId).AddAgent(new AjoutAgentRequestDto { Email = "a@example.test" }, CancellationToken.None);

        var objet = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status403Forbidden, objet.StatusCode);
        Assert.AreEqual(ApiErrorCodes.AgenceManagerRequired, ((ApiError)objet.Value!).Code);
    }

    [TestMethod]
    public async Task UnknownProfessionalShouldGetNotFound()
    {
        _service.Erreur = new AgentNotFoundException();

        var result = await CreateController(UserId).GetCandidat("inconnu@example.test", CancellationToken.None);

        AssertError<NotFoundObjectResult>(result, ApiErrorCodes.AgentNotFound);
    }

    [TestMethod]
    public async Task InvalidEmailShouldGetBadRequest()
    {
        _service.Erreur = new AgentEmailInvalideException();

        var result = await CreateController(UserId).GetCandidat("pas-un-mail", CancellationToken.None);

        AssertError<BadRequestObjectResult>(result, ApiErrorCodes.AgentEmailInvalid);
    }

    [TestMethod]
    [DataRow(ConflitEquipeAgence.DansUneAutreAgence, ApiErrorCodes.AgentAlreadyInAnotherAgency)]
    [DataRow(ConflitEquipeAgence.DernierGestionnaire, ApiErrorCodes.LastManagerCannotBeRemoved)]
    [DataRow(ConflitEquipeAgence.RetraitDeSoiMeme, ApiErrorCodes.CannotRemoveSelf)]
    [DataRow(ConflitEquipeAgence.AnnoncesEnCours, ApiErrorCodes.AgentHasListings)]
    public async Task TeamConflictShouldGetConflictWithItsCode(ConflitEquipeAgence conflit, string code)
    {
        _service.Erreur = new ConflitEquipeAgenceException(conflit, "Refus.");

        var result = await CreateController(UserId).RemoveAgent(11, CancellationToken.None);

        AssertError<ConflictObjectResult>(result, code);
    }

    [TestMethod]
    public async Task CandidateShouldExposeOnlyProfessionalDataAndItsStatus()
    {
        var result = await CreateController(UserId).GetCandidat("antoine@example.test", CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.AreEqual("Antoine", json.GetProperty("firstName").GetString());
        Assert.AreEqual("AGENT_IMMOBILIER", json.GetProperty("role").GetString());
        Assert.AreEqual("AUTRE_AGENCE", json.GetProperty("status").GetString());
        Assert.IsFalse(json.TryGetProperty("agenceId", out _));
        Assert.AreEqual(UserId, _service.ReceivedUserId);
    }

    [TestMethod]
    public async Task AddShouldReturnTheNewTeamMember()
    {
        var result = await CreateController(UserId).AddAgent(
            new AjoutAgentRequestDto { Email = "antoine@example.test" }, CancellationToken.None);

        var json = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value, WebJson);
        Assert.AreEqual(20, json.GetProperty("id").GetInt32());
        Assert.AreEqual("antoine@example.test", _service.ReceivedEmail);
    }

    [TestMethod]
    public async Task RemoveShouldReturnNoContent()
    {
        var result = await CreateController(UserId).RemoveAgent(11, CancellationToken.None);

        Assert.IsInstanceOfType<NoContentResult>(result);
    }

    private static void AssertError<TResult>(IActionResult result, string code)
        where TResult : ObjectResult
    {
        Assert.IsInstanceOfType<TResult>(result);
        Assert.AreEqual(code, ((ApiError)((TResult)result).Value!).Code);
    }

    private GestionRattachementAgentController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new GestionRattachementAgentController(_service, NullLogger<GestionRattachementAgentController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubRattachementAgentService : IRattachementAgentService
    {
        public Exception? Erreur { get; set; }
        public string? ReceivedUserId { get; private set; }
        public string? ReceivedEmail { get; private set; }

        public Task<CandidatEquipeAgence> RechercherCandidatAsync(
            string identityUserId, string? email, CancellationToken cancellationToken) =>
            Repondre(identityUserId, email, new CandidatEquipeAgence(
                20, "Antoine", "Laurent", "antoine@example.test", RoleMembreEquipe.AgentImmobilier,
                EtatRattachementProfessionnel.AutreAgence));

        public Task<MembreEquipeAgence> AjouterAsync(string identityUserId, string? email, CancellationToken cancellationToken) =>
            Repondre(identityUserId, email, new MembreEquipeAgence(
                20, "Antoine", "Laurent", null, RoleMembreEquipe.AgentImmobilier,
                new ContactMembreEquipe("antoine@example.test", null), 0, StatutMembreEquipe.Actif));

        public Task RetirerAsync(string identityUserId, int agentId, CancellationToken cancellationToken) =>
            Repondre(identityUserId, null, true);

        private Task<T> Repondre<T>(string identityUserId, string? email, T valeur)
        {
            ReceivedUserId = identityUserId;
            ReceivedEmail = email;
            return Erreur is null ? Task.FromResult(valeur) : Task.FromException<T>(Erreur);
        }
    }
}
