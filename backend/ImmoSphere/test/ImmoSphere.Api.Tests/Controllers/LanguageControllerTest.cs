using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public class LanguageControllerTest
{
    [TestMethod]
    [DataRow(LanguageUpdateResult.Updated, 204)]
    [DataRow(LanguageUpdateResult.InvalidLanguage, 400)]
    [DataRow(LanguageUpdateResult.UserNotFound, 404)]
    public async Task MapsServiceResultAndForwardsSubject(LanguageUpdateResult result, int status)
    {
        var service = new FakeLanguageService(result);
        var controller = new LanguageController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(JwtRegisteredClaimNames.Sub, "42")], "Bearer"))
                }
            }
        };

        var response = await controller.Update(" NL ", default);

        Assert.AreEqual(status, ((IStatusCodeActionResult)response).StatusCode);
        Assert.AreEqual("42", service.UserId);
        Assert.AreEqual(" NL ", service.Language);
    }

    [TestMethod]
    public async Task MissingSubjectDoesNotCallService()
    {
        var service = new FakeLanguageService(LanguageUpdateResult.Updated);
        var controller = new LanguageController(service)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        Assert.IsInstanceOfType<UnauthorizedResult>(await controller.Update("fr", default));
        Assert.IsNull(service.UserId);
    }

    private class FakeLanguageService(LanguageUpdateResult result) : ILanguageService
    {
        public string? UserId { get; private set; }
        public string? Language { get; private set; }

        public Task<LanguageUpdateResult> UpdateLanguageAsync(
            string userId, string? language, CancellationToken cancellationToken)
        {
            UserId = userId;
            Language = language;
            return Task.FromResult(result);
        }
    }
}
