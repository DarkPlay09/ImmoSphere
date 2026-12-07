using System.Text.Json;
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
public sealed class BienAvisControllerTest
{
    private const int BienId = 2;

    [TestMethod]
    public async Task GetByBienShouldReturnOkWithTheSameJsonShapeAsTheAgency()
    {
        var service = new StubAvisService(new PageAvis
        {
            Resume = new ResumeAvis { NoteMoyenne = 3.8, NombreAvis = 12, Repartition = [new RepartitionNote(5, 4)] },
            Page = 2,
            TaillePage = 5,
            Avis =
            [
                new AvisAgence
                {
                    Id = 26,
                    NomAuteur = "John D.",
                    Note = 5,
                    Commentaire = "Vendeur sérieux.",
                    DatePublication = new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc),
                },
            ],
        });

        ActionResult<AvisPageDto> action = await CreateController(service).GetByBien(
            BienId,
            new AvisQuery { Page = "2", PageSize = "5" },
            CancellationToken.None);

        var dto = (action.Result as OkObjectResult)?.Value as AvisPageDto;
        Assert.IsNotNull(dto);
        Assert.AreEqual(BienId, service.ReceivedBienId);
        Assert.AreEqual((2, 5), (service.ReceivedPage, service.ReceivedTaillePage));

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(dto, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        var root = json.RootElement;
        CollectionAssert.AreEqual(
            new[] { "averageRating", "reviewCount", "ratingDistribution", "page", "pageSize", "reviews" },
            root.EnumerateObject().Select(p => p.Name).ToArray());
        CollectionAssert.AreEqual(
            new[] { "id", "authorName", "rating", "comment", "publishedAt", "reportedByCurrentUser" },
            root.GetProperty("reviews")[0].EnumerateObject().Select(p => p.Name).ToArray());
        Assert.AreEqual("John D.", root.GetProperty("reviews")[0].GetProperty("authorName").GetString());
    }

    [TestMethod]
    [DataRow("abc", null, ApiErrorCodes.InvalidPage)]
    [DataRow(null, "1.5", ApiErrorCodes.InvalidPageSize)]
    public async Task NonIntegerPaginationShouldReturnBadRequestWithoutCallingService(
        string? page,
        string? pageSize,
        string expectedCode)
    {
        var service = new StubAvisService(new PageAvis());

        var action = await CreateController(service).GetByBien(
            BienId,
            new AvisQuery { Page = page, PageSize = pageSize },
            CancellationToken.None);

        AssertError<BadRequestObjectResult>(action, expectedCode);
        Assert.AreEqual(0, service.CallCount);
    }

    [TestMethod]
    [DataRow(ParametrePaginationAvis.Page, ApiErrorCodes.InvalidPage)]
    [DataRow(ParametrePaginationAvis.TaillePage, ApiErrorCodes.InvalidPageSize)]
    public async Task OutOfRangePaginationShouldReturnBadRequestWithStableCode(
        ParametrePaginationAvis parametre,
        string expectedCode)
    {
        var service = new StubAvisService(new PaginationAvisInvalideException(parametre, "hors limites"));

        var action = await CreateController(service).GetByBien(BienId, new AvisQuery(), CancellationToken.None);

        AssertError<BadRequestObjectResult>(action, expectedCode);
    }

    [TestMethod]
    public async Task UnknownPropertyShouldReturnNotFoundWithBienNotFoundCode()
    {
        var service = new StubAvisService(new BienNotFoundException(BienId));

        var action = await CreateController(service).GetByBien(BienId, new AvisQuery(), CancellationToken.None);

        AssertError<NotFoundObjectResult>(action, ApiErrorCodes.BienNotFound);
    }

    private static BienAvisController CreateController(IAvisService service) =>
        new(service, NullLogger<BienAvisController>.Instance);

    private static void AssertError<TResult>(ActionResult<AvisPageDto> action, string expectedCode)
        where TResult : ObjectResult
    {
        var error = (action.Result as TResult)?.Value as ApiError;
        Assert.IsNotNull(error);
        Assert.AreEqual(expectedCode, error.Code);
    }

    private sealed class StubAvisService : IAvisService
    {
        private readonly PageAvis? _page;
        private readonly Exception? _exception;

        public StubAvisService(PageAvis page) => _page = page;

        public StubAvisService(Exception exception) => _exception = exception;

        public int CallCount { get; private set; }
        public int? ReceivedBienId { get; private set; }
        public int? ReceivedPage { get; private set; }
        public int? ReceivedTaillePage { get; private set; }

        public Task<PageAvis> GetByBienAsync(
            int bienId,
            int page,
            int taillePage,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            ReceivedBienId = bienId;
            ReceivedPage = page;
            ReceivedTaillePage = taillePage;
            return _exception is null ? Task.FromResult(_page!) : Task.FromException<PageAvis>(_exception);
        }

        public Task<PageAvis> GetByAgenceAsync(
            int agenceId,
            int page,
            int taillePage,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
