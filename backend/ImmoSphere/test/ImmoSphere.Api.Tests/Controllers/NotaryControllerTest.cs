using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Api.Controllers.Notaries;
using ImmoSphere.Api.Dtos.Notaries;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Exceptions.Notaries;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class NotaryControllerTest
{
    [TestMethod]
    public async Task GetAllReturnsOkWithMappedNotaries()
    {
        var service = new StubService([
            new Notary
            {
                Id = "notary-1", FullName = "Claire Dubois", Province = "Liège",
                Languages = ["FR", "NL"], Email = "claire@example.test",
                Street = "Rue de la Station", Number = "12A", Box = "3",
                PostalCode = "4000", City = "Liège", Description = "Étude notariale de démonstration.",
                IsVerified = true, IsBceValidated = true
            },
            new Notary
            {
                Id = "notary-2", FullName = "Julien Lambert", Province = "Namur",
                Languages = ["EN"], Email = "julien@example.test"
            }
        ]);

        var result = await CreateController(service).GetAllNotariesAsync();

        var ok = result as OkObjectResult;
        Assert.IsNotNull(ok);
        Assert.AreEqual(StatusCodes.Status200OK, ok.StatusCode);
        var notaries = ok.Value as List<NotaryResponseDto>;
        Assert.IsNotNull(notaries);
        Assert.AreEqual(2, notaries.Count);
        Assert.AreEqual("notary-1", notaries[0].Id);
        Assert.AreEqual("Claire Dubois", notaries[0].FullName);
        Assert.IsTrue(notaries[0].IsVerified);
        Assert.IsTrue(notaries[0].IsBceValidated);
        Assert.IsFalse(notaries[0].IsIdentityVerified);
        Assert.AreEqual("Liège", notaries[0].Province);
        Assert.AreEqual("claire@example.test", notaries[0].Email);
        Assert.AreEqual("Rue de la Station", notaries[0].Street);
        Assert.AreEqual("12A", notaries[0].Number);
        Assert.AreEqual("3", notaries[0].Box);
        Assert.AreEqual("4000", notaries[0].PostalCode);
        Assert.AreEqual("Liège", notaries[0].City);
        Assert.AreEqual("Étude notariale de démonstration.", notaries[0].Description);
        CollectionAssert.AreEqual(new[] { "FR", "NL" }, notaries[0].Languages.ToArray());
        Assert.AreEqual("notary-2", notaries[1].Id);
        Assert.AreEqual("Julien Lambert", notaries[1].FullName);
        Assert.IsFalse(notaries[1].IsVerified);
        Assert.AreEqual("Namur", notaries[1].Province);
        Assert.AreEqual("julien@example.test", notaries[1].Email);
        Assert.IsNull(notaries[1].Street);
        Assert.IsNull(notaries[1].Number);
        Assert.IsNull(notaries[1].Box);
        Assert.IsNull(notaries[1].PostalCode);
        Assert.IsNull(notaries[1].City);
        Assert.IsNull(notaries[1].Description);
        CollectionAssert.AreEqual(new[] { "EN" }, notaries[1].Languages.ToArray());
        Assert.AreEqual(1, service.CallCount);
    }

    [TestMethod]
    public async Task GetAllReturnsOkWithEmptyList()
    {
        var result = await CreateController(new StubService([])).GetAllNotariesAsync();

        var ok = result as OkObjectResult;
        Assert.IsNotNull(ok);
        Assert.AreEqual(StatusCodes.Status200OK, ok.StatusCode);
        var notaries = ok.Value as List<NotaryResponseDto>;
        Assert.IsNotNull(notaries);
        Assert.AreEqual(0, notaries.Count);
    }

    [TestMethod]
    [DataRow("database")]
    [DataRow("timeout")]
    [DataRow("unexpected")]
    public async Task GetAllReturnsGenericProblemWhenServiceFails(string failure)
    {
        const string internalMessage = "Internal database details must not be exposed";
        Exception exception = failure switch
        {
            "database" => new System.Data.DataException(internalMessage),
            "timeout" => new TimeoutException(internalMessage),
            _ => new InvalidOperationException(internalMessage)
        };
        var service = new StubService([], exception);

        var result = await CreateController(service).GetAllNotariesAsync();

        var error = result as ObjectResult;
        Assert.IsNotNull(error);
        Assert.AreEqual(StatusCodes.Status500InternalServerError, error.StatusCode);
        var problem = error.Value as ProblemDetails;
        Assert.IsNotNull(problem);
        Assert.AreEqual(StatusCodes.Status500InternalServerError, problem.Status);
        Assert.AreEqual("Une erreur interne est survenue.", problem.Detail);
        Assert.AreEqual(1, service.CallCount);
    }

    [TestMethod]
    public async Task SearchReturnsOkWithMappedNotaryAndForwardsFilters()
    {
        var service = new StubService([new Notary
        {
            Id = "notary-1", FullName = "Claire Dubois", Province = "Liège",
            Languages = ["FR", "NL"], Email = "claire@example.test",
            Street = "Rue de la Station", Number = "12A", Box = null,
            PostalCode = "4000", City = "Liège", Description = "Ventes immobilières."
        }]);

        var result = await CreateController(service).SearchNotariesAsync("Dubois", "liege", "Liège");

        var ok = result as OkObjectResult;
        Assert.IsNotNull(ok);
        Assert.AreEqual(StatusCodes.Status200OK, ok.StatusCode);
        var notaries = ok.Value as List<NotaryResponseDto>;
        Assert.IsNotNull(notaries);
        Assert.AreEqual(1, notaries.Count);
        var notary = notaries[0];
        Assert.AreEqual("notary-1", notary.Id);
        Assert.AreEqual("Claire Dubois", notary.FullName);
        Assert.AreEqual("Liège", notary.Province);
        CollectionAssert.AreEqual(new[] { "FR", "NL" }, notary.Languages.ToArray());
        Assert.AreEqual("claire@example.test", notary.Email);
        Assert.AreEqual("Rue de la Station", notary.Street);
        Assert.AreEqual("12A", notary.Number);
        Assert.IsNull(notary.Box);
        Assert.AreEqual("4000", notary.PostalCode);
        Assert.AreEqual("Liège", notary.City);
        Assert.AreEqual("Ventes immobilières.", notary.Description);
        Assert.AreEqual("Dubois", service.ReceivedName);
        Assert.AreEqual("liege", service.ReceivedCity);
        Assert.AreEqual("Liège", service.ReceivedProvince);
        Assert.AreEqual(1, service.CallCount);
    }

    [TestMethod]
    public async Task SearchReturnsOkWithEmptyList()
    {
        var result = await CreateController(new StubService([])).SearchNotariesAsync(name: "Unknown");
        var ok = result as OkObjectResult;
        Assert.IsNotNull(ok);
        Assert.AreEqual(StatusCodes.Status200OK, ok.StatusCode);
        Assert.IsNotNull(ok.Value as List<NotaryResponseDto>);
        Assert.AreEqual(0, ((List<NotaryResponseDto>)ok.Value!).Count);
    }

    [TestMethod]
    public async Task SearchWithoutFiltersForwardsNullValues()
    {
        var service = new StubService([new Notary { Id = "notary-1" }]);
        var result = await CreateController(service).SearchNotariesAsync();
        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.IsNull(service.ReceivedName);
        Assert.IsNull(service.ReceivedCity);
        Assert.IsNull(service.ReceivedProvince);
        Assert.AreEqual(1, service.CallCount);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task SearchReturnsBadRequestForInvalidCriteria(bool tooLong)
    {
        Exception failure = tooLong ? new RechercheTropLongueException(100)
            : new InvalidNotarySearchException("Critère invalide.");
        var result = await CreateController(new StubService([], failure)).SearchNotariesAsync("Dubois");
        var badRequest = result as BadRequestObjectResult;
        Assert.IsNotNull(badRequest);
        Assert.AreEqual(StatusCodes.Status400BadRequest, badRequest.StatusCode);
        Assert.IsNotNull(badRequest.Value);
        Assert.AreEqual(failure.Message, badRequest.Value.GetType().GetProperty("message")?.GetValue(badRequest.Value));
    }

    [TestMethod]
    [DataRow("database")]
    [DataRow("timeout")]
    [DataRow("unexpected")]
    public async Task SearchReturnsGenericProblemWhenServiceFails(string failure)
    {
        const string internalMessage = "Internal database details";
        Exception exception = failure switch
        {
            "database" => new System.Data.DataException(internalMessage),
            "timeout" => new TimeoutException(internalMessage),
            _ => new InvalidOperationException(internalMessage)
        };
        var service = new StubService([], exception);
        var result = await CreateController(service).SearchNotariesAsync(city: "Liège");
        var error = result as ObjectResult;
        Assert.IsNotNull(error);
        Assert.AreEqual(StatusCodes.Status500InternalServerError, error.StatusCode);
        var problem = error.Value as ProblemDetails;
        Assert.IsNotNull(problem);
        Assert.AreEqual(StatusCodes.Status500InternalServerError, problem.Status);
        Assert.AreEqual("Une erreur interne est survenue.", problem.Detail);
        Assert.AreEqual(1, service.CallCount);
    }

    [TestMethod]
    public async Task GetByIdReturnsOkWithMappedNotary()
    {
        var service = new StubService([
            new Notary { Id = "notary-2" },
            new Notary
            {
                Id = "notary-1", FullName = "Claire Dubois", Province = "Liège",
                Languages = ["FR", "NL"], Email = "claire@example.test",
                Street = "Rue de la Station", Number = "12A", Box = "3",
                PostalCode = "4000", City = "Liège", Description = "Étude notariale.",
                IsVerified = true, IsBceValidated = true
            }
        ]);

        var result = await CreateController(service).GetNotaryByIdAsync("notary-1");

        var ok = result as OkObjectResult;
        Assert.IsNotNull(ok);
        Assert.AreEqual(StatusCodes.Status200OK, ok.StatusCode);
        var notary = ok.Value as NotaryResponseDto;
        Assert.IsNotNull(notary);
        Assert.AreEqual("notary-1", notary.Id);
        Assert.AreEqual("Claire Dubois", notary.FullName);
        Assert.AreEqual("Liège", notary.Province);
        Assert.AreEqual("claire@example.test", notary.Email);
        Assert.AreEqual("Rue de la Station", notary.Street);
        Assert.AreEqual("12A", notary.Number);
        Assert.AreEqual("3", notary.Box);
        Assert.AreEqual("4000", notary.PostalCode);
        Assert.AreEqual("Liège", notary.City);
        Assert.AreEqual("Étude notariale.", notary.Description);
        CollectionAssert.AreEqual(new[] { "FR", "NL" }, notary.Languages.ToArray());
        Assert.IsTrue(notary.IsVerified);
        Assert.IsTrue(notary.IsBceValidated);
        Assert.IsFalse(notary.IsIdentityVerified);
        Assert.AreEqual("notary-1", service.ReceivedId);
        Assert.AreEqual(1, service.CallCount);
    }

    [TestMethod]
    public async Task GetByIdReturnsReviewsAndTheirSummary()
    {
        var date = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var service = new StubService([new Notary
        {
            Id = "notary-1",
            Reviews = [
                new AvisAgence { Id = 3, NomAuteur = "Marie D.", Note = 5, Commentaire = "Très bien", DatePublication = date },
                new AvisAgence { Id = 2, NomAuteur = "Alex R.", Note = 5, DatePublication = date.AddDays(-1) },
                new AvisAgence { Id = 1, NomAuteur = "Alice B.", Note = 4, DatePublication = date.AddDays(-2) }
            ]
        }]);

        var result = await CreateController(service).GetNotaryByIdAsync("notary-1");
        var dto = (result as OkObjectResult)?.Value as NotaryResponseDto;

        Assert.IsNotNull(dto);
        Assert.IsNotNull(dto.ReviewSummary);
        Assert.AreEqual(4.7, dto.ReviewSummary.AverageRating);
        Assert.AreEqual(3, dto.ReviewSummary.ReviewCount);
        CollectionAssert.AreEqual(new[] { 5, 4, 3, 2, 1 }, dto.ReviewSummary.RatingDistribution.Select(n => n.Rating).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 1, 0, 0, 0 }, dto.ReviewSummary.RatingDistribution.Select(n => n.Count).ToArray());
        Assert.IsNotNull(dto.Reviews);
        CollectionAssert.AreEqual(new[] { 3, 2, 1 }, dto.Reviews.Select(a => a.Id).ToArray());
        Assert.AreEqual("Marie D.", dto.Reviews[0].AuthorName);
        Assert.AreEqual("Très bien", dto.Reviews[0].Comment);
        Assert.AreEqual(5, dto.Reviews[0].Rating);
        Assert.AreEqual(date, dto.Reviews[0].PublishedAt);
    }

    [TestMethod]
    public async Task GetByIdReturnsEmptyReviewListAndSummaryWhenThereAreNoReviews()
    {
        var service = new StubService([new Notary { Id = "notary-1" }]);
        var result = await CreateController(service).GetNotaryByIdAsync("notary-1");
        var dto = (result as OkObjectResult)?.Value as NotaryResponseDto;

        Assert.IsNotNull(dto);
        Assert.IsNotNull(dto.Reviews);
        Assert.AreEqual(0, dto.Reviews.Count);
        Assert.IsNotNull(dto.ReviewSummary);
        Assert.IsNull(dto.ReviewSummary.AverageRating);
        Assert.AreEqual(0, dto.ReviewSummary.ReviewCount);
        CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0 }, dto.ReviewSummary.RatingDistribution.Select(n => n.Count).ToArray());
    }

    [TestMethod]
    public async Task GetByIdReturnsNotFoundWhenNotaryDoesNotExist()
    {
        var service = new StubService([new Notary { Id = "notary-1" }]);

        var result = await CreateController(service).GetNotaryByIdAsync("unknown");

        var notFound = result as NotFoundResult;
        Assert.IsNotNull(notFound);
        Assert.AreEqual(StatusCodes.Status404NotFound, notFound.StatusCode);
        Assert.AreEqual("unknown", service.ReceivedId);
        Assert.AreEqual(1, service.CallCount);
    }

    [TestMethod]
    [DataRow("database")]
    [DataRow("timeout")]
    [DataRow("unexpected")]
    public async Task GetByIdReturnsGenericProblemWhenServiceFails(string failure)
    {
        const string internalMessage = "Internal database details";
        Exception exception = failure switch
        {
            "database" => new System.Data.DataException(internalMessage),
            "timeout" => new TimeoutException(internalMessage),
            _ => new InvalidOperationException(internalMessage)
        };
        var service = new StubService([], exception);

        var result = await CreateController(service).GetNotaryByIdAsync("notary-1");

        var error = result as ObjectResult;
        Assert.IsNotNull(error);
        Assert.AreEqual(StatusCodes.Status500InternalServerError, error.StatusCode);
        var problem = error.Value as ProblemDetails;
        Assert.IsNotNull(problem);
        Assert.AreEqual("Une erreur interne est survenue.", problem.Detail);
        Assert.AreEqual(1, service.CallCount);
    }

    private static NotaryController CreateController(INotariesService service) =>
        new(service, NullLogger<NotaryController>.Instance);

    private sealed class StubService(IReadOnlyList<Notary> notaries, Exception? exception = null)
        : INotariesService
    {
        public int CallCount { get; private set; }

        public string? ReceivedId { get; private set; }
        public string? ReceivedName { get; private set; }
        public string? ReceivedCity { get; private set; }
        public string? ReceivedProvince { get; private set; }

        public Task<Notary?> GetNotaryByIdAsync(string id)
        {
            ReceivedId = id;
            CallCount++;
            return exception is null
                ? Task.FromResult(notaries.SingleOrDefault(n => n.Id == id))
                : Task.FromException<Notary?>(exception);
        }

        public Task<IReadOnlyList<Notary>> SearchNotariesAsync(string? name, string? city,
            string? province)
        {
            ReceivedName = name;
            ReceivedCity = city;
            ReceivedProvince = province;
            return GetAllNotariesAsync();
        }

        public Task<IReadOnlyList<Notary>> GetAllNotariesAsync()
        {
            CallCount++;
            return exception is null
                ? Task.FromResult(notaries)
                : Task.FromException<IReadOnlyList<Notary>>(exception);
        }
    }
}
