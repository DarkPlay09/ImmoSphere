using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class AvisControllerTest
{
    [TestMethod]
    public async Task GetByAgenceShouldReturnOkWithMappedPage()
    {
        var service = new StubAvisService(new PageAvis
        {
            Resume = new ResumeAvis { NoteMoyenne = 4.7, NombreAvis = 3, Repartition = [new RepartitionNote(5, 3)] },
            Page = 2,
            TaillePage = 5,
        });
        var controller = CreateController(service);
        using var cancellation = new CancellationTokenSource();

        ActionResult<AvisPageDto> action = await controller.GetByAgence(
            33,
            new AvisQuery { Page = "2", PageSize = "5" },
            cancellation.Token);

        var ok = action.Result as OkObjectResult;
        Assert.IsNotNull(ok);
        var dto = ok.Value as AvisPageDto;
        Assert.IsNotNull(dto);
        Assert.AreEqual(4.7, dto.AverageRating);
        Assert.AreEqual(3, dto.ReviewCount);
        Assert.AreEqual(33, service.ReceivedAgenceId);
        Assert.AreEqual(2, service.ReceivedPage);
        Assert.AreEqual(5, service.ReceivedTaillePage);
        Assert.AreEqual(cancellation.Token, service.ReceivedToken);
    }

    [TestMethod]
    public async Task GetByAgenceWithoutPaginationShouldUseDefaults()
    {
        var service = new StubAvisService(new PageAvis());
        var controller = CreateController(service);

        await controller.GetByAgence(33, new AvisQuery(), CancellationToken.None);

        Assert.AreEqual(PaginationAvis.PageParDefaut, service.ReceivedPage);
        Assert.AreEqual(PaginationAvis.TailleParDefaut, service.ReceivedTaillePage);
    }

    [TestMethod]
    public async Task NonIntegerPageShouldReturnBadRequestWithoutCallingService()
    {
        var service = new StubAvisService(new PageAvis());
        var controller = CreateController(service);

        ActionResult<AvisPageDto> action =
            await controller.GetByAgence(33, new AvisQuery { Page = "abc" }, CancellationToken.None);

        AssertError<BadRequestObjectResult>(action, ApiErrorCodes.InvalidPage);
        Assert.AreEqual(0, service.CallCount);
    }

    [TestMethod]
    [DataRow(ParametrePaginationAvis.Page, ApiErrorCodes.InvalidPage)]
    [DataRow(ParametrePaginationAvis.TaillePage, ApiErrorCodes.InvalidPageSize)]
    public async Task OutOfRangePaginationShouldReturnBadRequestWithStableCode(
        ParametrePaginationAvis parametre,
        string expectedCode)
    {
        var controller = CreateController(new StubAvisService(new PaginationAvisInvalideException(parametre, "Hors limites")));

        ActionResult<AvisPageDto> action =
            await controller.GetByAgence(33, new AvisQuery { Page = "0" }, CancellationToken.None);

        AssertError<BadRequestObjectResult>(action, expectedCode);
    }

    [TestMethod]
    public async Task UnknownAgenceShouldReturnNotFoundWithAgencyCode()
    {
        var controller = CreateController(new StubAvisService(new AgenceNotFoundException(999)));

        ActionResult<AvisPageDto> action = await controller.GetByAgence(999, new AvisQuery(), CancellationToken.None);

        AssertError<NotFoundObjectResult>(action, ApiErrorCodes.AgenceNotFound);
    }

    private static AvisController CreateController(IAvisService service) =>
        new(service, NullLogger<AvisController>.Instance);

    private static void AssertError<TResult>(ActionResult<AvisPageDto> action, string expectedCode)
        where TResult : ObjectResult
    {
        var result = action.Result as TResult;
        Assert.IsNotNull(result);
        var error = result.Value as ApiError;
        Assert.IsNotNull(error);
        Assert.AreEqual(expectedCode, error.Code);
    }

    private sealed class StubAvisService : IAvisService
    {
        private readonly PageAvis? _page;
        private readonly Exception? _exception;

        public StubAvisService(PageAvis page)
        {
            _page = page;
        }

        public StubAvisService(Exception exception)
        {
            _exception = exception;
        }

        public int CallCount { get; private set; }
        public int? ReceivedAgenceId { get; private set; }
        public int? ReceivedPage { get; private set; }
        public int? ReceivedTaillePage { get; private set; }
        public CancellationToken ReceivedToken { get; private set; }

        public Task<PageAvis> GetByAgenceAsync(
            int agenceId,
            int page,
            int taillePage,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            ReceivedAgenceId = agenceId;
            ReceivedPage = page;
            ReceivedTaillePage = taillePage;
            ReceivedToken = cancellationToken;
            return _exception is null ? Task.FromResult(_page!) : Task.FromException<PageAvis>(_exception);
        }

        public Task<PageAvis> GetByBienAsync(
            int bienId,
            int page,
            int taillePage,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
