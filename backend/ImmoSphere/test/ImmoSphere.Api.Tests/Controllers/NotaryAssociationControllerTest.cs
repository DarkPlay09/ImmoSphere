using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ImmoSphere.Api.Controllers.Notaries;
using ImmoSphere.Api.Dtos.Notaries;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Exceptions.Notaries;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class NotaryAssociationControllerTest
{
    [TestMethod]
    public async Task CreateUsesAuthenticatedUserAndReturnsReceipt()
    {
        var service = new StubService();
        var result = await CreateController(service, "client").CreateAsync(new("notary", 18, "Bonjour"));
        Assert.IsInstanceOfType<OkObjectResult>(result);
        var receipt = (NotaryAssociationReceipt)((OkObjectResult)result).Value!;
        Assert.AreEqual("client", service.UserId);
        Assert.AreEqual("notary", receipt.NotaryId);
        Assert.AreEqual("18", receipt.FileId);
        Assert.AreEqual("pending", receipt.Status);
    }

    [TestMethod]
    public async Task MissingSessionReturnsUnauthorizedWithoutCallingService()
    {
        var service = new StubService();
        var result = await CreateController(service, null).CreateAsync(new("notary", 18, null));
        Assert.IsInstanceOfType<UnauthorizedObjectResult>(result);
        Assert.IsNull(service.UserId);
    }

    [TestMethod]
    [DataRow(400)]
    [DataRow(403)]
    [DataRow(404)]
    [DataRow(409)]
    public async Task ExpectedErrorsReturnCorrectStatus(int expectedStatus)
    {
        Exception failure = expectedStatus switch
        {
            400 => new ArgumentException(),
            403 => new UnauthorizedAccessException(),
            404 => new KeyNotFoundException(),
            _ => new NotaryAssociationConflictException()
        };
        var result = await CreateController(new StubService(failure), "client")
            .CreateAsync(new("notary", 18, null));
        Assert.AreEqual<int?>(expectedStatus, ((ObjectResult)result).StatusCode);
    }

    [TestMethod]
    public async Task GetReceivedRequestsUsesAuthenticatedNotaryAndReturnsCounts()
    {
        var service = new StubService();
        var result = await CreateController(service, "notary").GetReceivedRequestsAsync();
        Assert.IsInstanceOfType<OkObjectResult>(result);
        var data = (NotaryAssociationRequests)((OkObjectResult)result).Value!;
        Assert.AreEqual("notary", service.UserId);
        Assert.AreEqual(new NotaryAssociationRequestCounts(0, 0, 0), data.Counts);
        Assert.AreEqual(0, data.Requests.Count);
    }

    [TestMethod]
    public async Task GetReceivedRequestsWithoutSessionReturnsUnauthorized()
    {
        var service = new StubService();
        var result = await CreateController(service, null).GetReceivedRequestsAsync();
        Assert.IsInstanceOfType<UnauthorizedObjectResult>(result);
        Assert.IsNull(service.UserId);
    }

    [TestMethod]
    [DataRow(403)]
    [DataRow(500)]
    public async Task GetReceivedRequestsReturnsCorrectError(int expectedStatus)
    {
        Exception failure = expectedStatus == 403 ? new UnauthorizedAccessException() : new InvalidOperationException();
        var result = await CreateController(new StubService(failure), "notary").GetReceivedRequestsAsync();
        Assert.AreEqual<int?>(expectedStatus, ((ObjectResult)result).StatusCode);
    }

    [TestMethod]
    public void GetReceivedRequestsRequiresNotaryRoleWithoutRestrictingCreate()
    {
        var get = typeof(NotaryAssociationController).GetMethod(nameof(NotaryAssociationController.GetReceivedRequestsAsync))!;
        var post = typeof(NotaryAssociationController).GetMethod(nameof(NotaryAssociationController.CreateAsync))!;
        Assert.AreEqual("Notaire", get.GetCustomAttributes(typeof(AuthorizeAttribute), false)
            .Cast<AuthorizeAttribute>().Single().Roles);
        Assert.AreEqual(0, post.GetCustomAttributes(typeof(AuthorizeAttribute), false).Length);
    }

    private static NotaryAssociationController CreateController(StubService service, string? userId)
    {
        var identity = new ClaimsIdentity("test");
        if (userId is not null)
            identity.AddClaim(new Claim(JwtRegisteredClaimNames.Sub, userId));
        return new NotaryAssociationController(service, NullLogger<NotaryAssociationController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }

    private sealed class StubService(Exception? failure = null) : INotaryAssociationService
    {
        public string? UserId { get; private set; }

        public Task<NotaryAssociationRequests> GetReceivedRequestsAsync(string identityUserId)
        {
            UserId = identityUserId;
            if (failure is not null)
                return Task.FromException<NotaryAssociationRequests>(failure);
            return Task.FromResult(new NotaryAssociationRequests(new NotaryAssociationRequestCounts(0, 0, 0), []));
        }

        public Task<NotaryAssociationReceipt> CreateAsync(string identityUserId, string notaryId,
            int bienId, string? message)
        {
            UserId = identityUserId;
            if (failure is not null)
                return Task.FromException<NotaryAssociationReceipt>(failure);
            return Task.FromResult(new NotaryAssociationReceipt(Guid.NewGuid(), notaryId,
                bienId.ToString(), "Claire Dubois", null, "Maison", null, DateTime.UtcNow, "pending"));
        }
    }
}
