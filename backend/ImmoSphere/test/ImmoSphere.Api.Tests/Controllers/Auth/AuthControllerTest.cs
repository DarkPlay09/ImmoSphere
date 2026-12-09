using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using ImmoSphere.Api.Controllers.Auth;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers.Auth;

[TestClass]
public class AuthControllerTest
{
    [TestMethod]
    [DataRow(RoleNames.Notaire, true, true)]
    [DataRow(RoleNames.Notaire, false, false)]
    [DataRow(RoleNames.Client, false, false)]
    [DataRow(RoleNames.Client, true, false)]
    [DataRow(RoleNames.AgentImmobilier, true, false)]
    [DataRow(RoleNames.AgentGestionnaire, true, false)]
    [DataRow(RoleNames.Administrateur, true, false)]
    [DataRow(null, false, false)]
    public async Task GetCurrentUserReturnsNotaryManagementPermission(string? role, bool isVerified, bool expected)
    {
        var repository = new StubUserRepository(("user@example.test", null, role, isVerified));
        var result = await CreateController().GetCurrentUser(repository, default);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        var response = JsonSerializer.SerializeToElement(((OkObjectResult)result).Value);
        Assert.AreEqual("user-id", response.GetProperty("id").GetString());
        Assert.AreEqual(role, response.GetProperty("role").GetString());
        Assert.AreEqual(isVerified, response.GetProperty("isVerified").GetBoolean());
        Assert.AreEqual(expected, response.GetProperty("canAccessNotaryManagement").GetBoolean());
    }

    [TestMethod]
    public async Task GetCurrentUserReturnsUnauthorizedWhenAccountIsMissing()
    {
        var result = await CreateController().GetCurrentUser(new StubUserRepository(null), default);

        Assert.IsInstanceOfType<UnauthorizedResult>(result);
    }

    [TestMethod]
    [DataRow(null, "user@example.test")]
    [DataRow("user-id", null)]
    public async Task GetCurrentUserReturnsUnauthorizedWhenSessionIsInvalid(string? userId, string? email)
    {
        var result = await CreateController(userId, email).GetCurrentUser(new StubUserRepository(null), default);

        Assert.IsInstanceOfType<UnauthorizedObjectResult>(result);
    }

    private static AuthController CreateController(string? userId = "user-id", string? email = "user@example.test")
    {
        var identity = new ClaimsIdentity("test");
        if (userId != null)
            identity.AddClaim(new Claim(JwtRegisteredClaimNames.Sub, userId));
        if (email != null)
            identity.AddClaim(new Claim(JwtRegisteredClaimNames.Email, email));

        // Les autres dépendances ne sont pas utilisées par GetCurrentUser.
        return new AuthController(null!, null!, NullLogger<AuthController>.Instance, null!, null!)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }

    private sealed class StubUserRepository(
        (string Email, string? PhoneNumber, string? Role, bool IsVerified)? account) : IUserRepository
    {
        public Task<(string Email, string? PhoneNumber, string? Role, bool IsVerified)?> GetAccountInfoAsync(string userId)
            => Task.FromResult(account);

        public Task<(string Prenom, string Nom)?> GetProfileNameAsync(string identityUserId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(string Prenom, string Nom)?>(("Alice", "Demo"));

        public bool UserExists(string email) => throw new NotSupportedException();
        public Task<string?> FindUnconfirmedUserIdAsync(string email) => throw new NotSupportedException();
        public Task<string> CreateUserAsync(string name, string givenName, string email, string password,
            string accountType, string? bceNumber = null) => throw new NotSupportedException();
        public Task<bool> CheckPassFor(string login, string password) => throw new NotSupportedException();
        public Task<bool> IsEmailAvailableAsync(string userId, string email) => throw new NotSupportedException();
        public Task<(string Id, string GivenName, string Name, string Email, string? PhoneNumber)> UpdateProfileAsync(
            string userId, string givenName, string name, string email, string? phoneNumber,
            string? emailChangeToken = null) => throw new NotSupportedException();
    }
}
