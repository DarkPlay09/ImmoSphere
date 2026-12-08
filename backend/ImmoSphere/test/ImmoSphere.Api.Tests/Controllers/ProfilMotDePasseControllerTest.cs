using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.Profile;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Profil;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

/// <summary>Changement de mot de passe depuis le profil (UC26, US 26.10).</summary>
[TestClass]
public sealed class ProfilMotDePasseControllerTest
{
    private const string UserId = "identity-agent";
    private static readonly ChangePasswordRequestDto Request = new() { CurrentPassword = "Actuel-1a", NewPassword = "Nouveau-2b" };

    private StubChangementMotDePasseService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubChangementMotDePasseService();
    }

    [TestMethod]
    public async Task AnonymousUserShouldGetUnauthorized()
    {
        var result = await CreateController(null).ChangePassword(Request);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
        Assert.IsNull(_service.Received);
    }

    [TestMethod]
    public async Task SuccessShouldReturnNoContent()
    {
        var result = await CreateController(UserId).ChangePassword(Request);

        Assert.IsInstanceOfType<NoContentResult>(result);
        Assert.AreEqual((UserId, "Actuel-1a", "Nouveau-2b"), _service.Received);
    }

    [TestMethod]
    [DataRow(ResultatChangementMotDePasse.MotDePasseActuelIncorrect, ApiErrorCodes.CurrentPasswordIncorrect)]
    [DataRow(ResultatChangementMotDePasse.NouveauMotDePasseRefuse, ApiErrorCodes.PasswordTooWeak)]
    public async Task RefusalShouldReturnAStableCode(ResultatChangementMotDePasse resultat, string code)
    {
        _service.Resultat = resultat;

        var result = await CreateController(UserId).ChangePassword(Request);

        AssertError<BadRequestObjectResult>(result, code);
    }

    [TestMethod]
    public async Task DeletedAccountShouldGetUnauthorized()
    {
        _service.Resultat = ResultatChangementMotDePasse.UtilisateurIntrouvable;

        var result = await CreateController(UserId).ChangePassword(Request);

        AssertError<UnauthorizedObjectResult>(result, ApiErrorCodes.AuthenticationRequired);
    }

    private static void AssertError<TResult>(IActionResult result, string code)
        where TResult : ObjectResult
    {
        Assert.IsInstanceOfType<TResult>(result);
        Assert.AreEqual(code, ((ApiError)((TResult)result).Value!).Code);
    }

    private ProfilMotDePasseController CreateController(string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");

        return new ProfilMotDePasseController(_service, NullLogger<ProfilMotDePasseController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubChangementMotDePasseService : IChangementMotDePasseService
    {
        public ResultatChangementMotDePasse Resultat { get; set; } = ResultatChangementMotDePasse.Succes;
        public (string UserId, string? Actuel, string? Nouveau)? Received { get; private set; }

        public Task<ResultatChangementMotDePasse> ChangerAsync(string identityUserId, string? actuel, string? nouveau)
        {
            Received = (identityUserId, actuel, nouveau);
            return Task.FromResult(Resultat);
        }
    }
}
