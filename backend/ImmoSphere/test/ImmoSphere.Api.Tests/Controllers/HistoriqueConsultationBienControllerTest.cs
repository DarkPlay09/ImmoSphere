
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;

using ImmoSphere.Api.Controllers;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class HistoriqueConsultationBienControllerTest
{
    private StubService _service = null!;

    private HistoriqueConsultationBienController
        _controller = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubService();

        _controller = CreateController(
            _service,
            "user-1");
    }

    [TestMethod]
    public async Task GetHistoryShouldReturnOk()
    {
        var result = await _controller.GetHistory(
            CancellationToken.None);

        var ok = result as OkObjectResult;

        Assert.IsNotNull(ok);

        var json = JsonSerializer.SerializeToElement(
            ok.Value);

        Assert.AreEqual(2, json.GetArrayLength());

        Assert.AreEqual(
            5,
            json[0].GetProperty("propertyId").GetInt32());

        Assert.AreEqual(
            new DateTime(
                2026, 12, 16, 10, 0, 0,
                DateTimeKind.Utc),
            json[0].GetProperty("viewedAt").GetDateTime());

        Assert.AreEqual(
            "user-1",
            _service.ReceivedUserId);
    }

    [TestMethod]
    public async Task GetHistoryShouldReturnEmptyArray()
    {
        _service.Consultations = [];

        var result = await _controller.GetHistory(
            CancellationToken.None);

        var ok = result as OkObjectResult;

        Assert.IsNotNull(ok);

        var json = JsonSerializer.SerializeToElement(
            ok.Value);

        Assert.AreEqual(0, json.GetArrayLength());
    }

    [TestMethod]
    public async Task RecordShouldReturnNoContent()
    {
        var result = await _controller.RecordConsultation(
            5,
            CancellationToken.None);

        Assert.IsInstanceOfType<NoContentResult>(result);

        Assert.AreEqual(
            "user-1",
            _service.ReceivedUserId);

        Assert.AreEqual<int?>(
            5,
            _service.ReceivedBienId);

        Assert.AreEqual(
            "record",
            _service.ReceivedAction);
    }

    [TestMethod]
    public async Task ClearShouldReturnNoContent()
    {
        var result = await _controller.ClearHistory(
            CancellationToken.None);

        Assert.IsInstanceOfType<NoContentResult>(result);

        Assert.AreEqual(
            "user-1",
            _service.ReceivedUserId);

        Assert.AreEqual(
            "clear",
            _service.ReceivedAction);
    }

    [TestMethod]
    public async Task MissingIdentityShouldReturnUnauthorized()
    {
        var controller = CreateController(
            _service,
            null);

        var result = await controller.GetHistory(
            CancellationToken.None);

        Assert.IsInstanceOfType<UnauthorizedObjectResult>(
            result);

        Assert.IsNull(_service.ReceivedUserId);
    }

    [TestMethod]
    public async Task AnonymousRecordShouldReturnUnauthorized()
    {
        var controller = CreateController(
            _service,
            null);

        var result = await controller.RecordConsultation(
            5,
            CancellationToken.None);

        Assert.IsInstanceOfType<UnauthorizedObjectResult>(
            result);

        Assert.IsNull(_service.ReceivedAction);
    }

    [TestMethod]
    public async Task AnonymousClearShouldReturnUnauthorized()
    {
        var controller = CreateController(
            _service,
            null);

        var result = await controller.ClearHistory(
            CancellationToken.None);

        Assert.IsInstanceOfType<UnauthorizedObjectResult>(
            result);

        Assert.IsNull(_service.ReceivedAction);
    }

    [TestMethod]
    public async Task MissingProfileShouldReturnForbidden()
    {
        _service.Exception =
            new UnauthorizedAccessException();

        var result = await _controller.GetHistory(
            CancellationToken.None);

        var forbidden = result as ObjectResult;

        Assert.IsNotNull(forbidden);

        Assert.AreEqual(
            403,
            forbidden.StatusCode);
    }

    [TestMethod]
    public async Task InvalidPropertyIdShouldReturnBadRequest()
    {
        _service.Exception =
            new ArgumentOutOfRangeException("bienId");

        var result = await _controller.RecordConsultation(
            -1,
            CancellationToken.None);

        Assert.IsInstanceOfType<BadRequestObjectResult>(
            result);
    }

    [TestMethod]
    public async Task MissingPropertyShouldReturnNotFound()
    {
        _service.Exception = new KeyNotFoundException();

        var result = await _controller.RecordConsultation(
            404,
            CancellationToken.None);

        Assert.IsInstanceOfType<NotFoundObjectResult>(
            result);
    }

    [TestMethod]
    public async Task ShouldTransmitCancellationToken()
    {
        using var cancellation =
            new CancellationTokenSource();

        await _controller.RecordConsultation(
            5,
            cancellation.Token);

        Assert.AreEqual(
            cancellation.Token,
            _service.ReceivedToken);
    }

    [TestMethod]
    public async Task ShouldUseAuthenticatedUserIdentity()
    {
        var controller = CreateController(
            _service,
            "user-2");

        await controller.ClearHistory(
            CancellationToken.None);

        Assert.AreEqual(
            "user-2",
            _service.ReceivedUserId);
    }

    private static HistoriqueConsultationBienController
        CreateController(
            IHistoriqueConsultationBienService service,
            string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                [
                    new Claim(
                        JwtRegisteredClaimNames.Sub,
                        userId)
                ],
                "Bearer");

        return new HistoriqueConsultationBienController(
            service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            }
        };
    }

    private sealed class StubService
        : IHistoriqueConsultationBienService
    {
        public Exception? Exception { get; set; }

        public string? ReceivedUserId { get; private set; }

        public int? ReceivedBienId { get; private set; }

        public string? ReceivedAction { get; private set; }

        public CancellationToken ReceivedToken
            { get; private set; }

        public IReadOnlyList<ConsultationBien>
            Consultations { get; set; } =
            [
                new ConsultationBien(
                    5,
                    new DateTime(
                        2026, 12, 16, 10, 0, 0,
                        DateTimeKind.Utc)),
                new ConsultationBien(
                    8,
                    new DateTime(
                        2026, 12, 15, 10, 0, 0,
                        DateTimeKind.Utc))
            ];

        public Task<IReadOnlyList<ConsultationBien>>
            GetRecentAsync(
                string identityUserId,
                CancellationToken cancellationToken = default)
        {
            Record(
                identityUserId,
                null,
                "list",
                cancellationToken);

            return Exception is null
                ? Task.FromResult(Consultations)
                : Task.FromException<IReadOnlyList<ConsultationBien>>(
                    Exception);
        }

        public Task RecordAsync(
            string identityUserId,
            int bienId,
            CancellationToken cancellationToken = default)
        {
            Record(
                identityUserId,
                bienId,
                "record",
                cancellationToken);

            return Exception is null
                ? Task.CompletedTask
                : Task.FromException(Exception);
        }

        public Task ClearAsync(
            string identityUserId,
            CancellationToken cancellationToken = default)
        {
            Record(
                identityUserId,
                null,
                "clear",
                cancellationToken);

            return Exception is null
                ? Task.CompletedTask
                : Task.FromException(Exception);
        }

        private void Record(
            string userId,
            int? bienId,
            string action,
            CancellationToken cancellationToken)
        {
            ReceivedUserId = userId;
            ReceivedBienId = bienId;
            ReceivedAction = action;
            ReceivedToken = cancellationToken;
        }
    }
}
