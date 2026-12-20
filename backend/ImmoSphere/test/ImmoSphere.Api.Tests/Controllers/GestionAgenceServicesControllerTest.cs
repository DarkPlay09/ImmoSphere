using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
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
public sealed class GestionAgenceServicesControllerTest
{
    [TestMethod]
    public async Task UpdateProfilReturns400WithAgenceServicesLimitExceededWhenLimitReached()
    {
        var controller = new GestionAgenceController(
            new FakeGestionAgenceService(),
            new ConfigurationAnnonces(),
            NullLogger<GestionAgenceController>.Instance);

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(JwtRegisteredClaimNames.Sub, "manager-1")],
                    "Test")),
            },
        };

        var request = new ProfilAgenceRequestDto
        {
            Name = "Immo Meuse",
            Services = ReferentielGestionAgence.Services.Take(11).ToList(),
        };

        var result = await controller.UpdateProfil(request, CancellationToken.None);

        var badRequest = result as BadRequestObjectResult;
        Assert.IsNotNull(badRequest);
        var error = badRequest.Value as ApiError;
        Assert.IsNotNull(error);
        Assert.AreEqual(ApiErrorCodes.AgenceServicesLimitExceeded, error.Code);
    }

    private sealed class FakeGestionAgenceService : IGestionAgenceService
    {
        public Task<ProfilGestionAgence> GetProfilAsync(string identityUserId, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<ProfilGestionAgence> UpdateProfilAsync(
            string identityUserId,
            ModificationProfilAgence modification,
            CancellationToken cancellationToken = default) =>
            throw new ProfilAgenceInvalideException(
                RegleProfilAgence.TropDeServices,
                "Limite de 10 services dépassée.");

        public Task<ProfilGestionAgence> ReplaceLogoAsync(
            string identityUserId,
            ReadOnlyMemory<byte> contenu,
            string contentType,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<ProfilGestionAgence> DeleteLogoAsync(string identityUserId, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }
}
