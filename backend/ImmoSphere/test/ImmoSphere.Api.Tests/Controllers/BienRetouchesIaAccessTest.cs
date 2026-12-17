using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.Biens;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Abonnement;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Tests.Controllers;

/// <summary>Protection de la modification d'images par IA (A4) : 403 PREMIUM_REQUIRED sans abonnement Premium actif.</summary>
[TestClass]
public sealed class BienRetouchesIaAccessTest
{
    [TestMethod]
    public async Task FreeAccountShouldReceive403PremiumRequiredOnAllAiPhotoEditEndpoints()
    {
        var controller = CreateController("identity-gratuit", premiumActif: false);
        var retoucheId = Guid.NewGuid();
        var request = new LancerRetouchePhotoIaRequest { Mode = "avance", Prompt = "Ajoute un tapis." };

        AssertPremiumRequired(await controller.StartAsync(1, 2, request, CancellationToken.None));
        AssertPremiumRequired(await controller.GenerateLocalAsync(null!, request, null!, CancellationToken.None));
        AssertPremiumRequired(await controller.AcceptLocalAsync(1, 2, null!, "", null!, CancellationToken.None));
        AssertPremiumRequired(await controller.GetAsync(1, 2, retoucheId, CancellationToken.None));
        AssertPremiumRequired(await controller.GetPreviewAsync(1, 2, retoucheId, CancellationToken.None));
        AssertPremiumRequired(await controller.AcceptAsync(1, 2, retoucheId, CancellationToken.None));
    }

    private static void AssertPremiumRequired(IActionResult result)
    {
        var objectResult = result as ObjectResult;
        Assert.IsNotNull(objectResult);
        Assert.AreEqual(StatusCodes.Status403Forbidden, objectResult.StatusCode);
        Assert.AreEqual(ApiErrorCodes.PremiumRequired, ((ApiError)objectResult.Value!).Code);
    }

    private static BienRetouchesIaController CreateController(string userId, bool premiumActif)
    {
        var identity = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId)], "Bearer");
        return new BienRetouchesIaController(null!, new StubAccesPremium(premiumActif))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
            },
        };
    }

    private sealed class StubAccesPremium(bool autorise) : IVerificationAccesPremiumService
    {
        public Task<StatutFonctionnalitesCompte> GetStatutCompteAsync(string identityUserId, CancellationToken cancellationToken) =>
            Task.FromResult(new StatutFonctionnalitesCompte(
                autorise,
                autorise ? "Premium" : null,
                new FonctionnalitesAbonnement(autorise, autorise, true),
                false,
                false));

        public Task<bool> PeutModifierLesImagesParIaAsync(string identityUserId, CancellationToken cancellationToken) =>
            Task.FromResult(autorise);
    }
}
