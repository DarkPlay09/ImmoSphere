using ImmoSphere.Api.Controllers.Notaries;
using ImmoSphere.Api.Dtos.Notaries;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class NotariesControllerTest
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
                PostalCode = "4000", City = "Liège", Description = "Étude notariale de démonstration."
            },
            new Notary
            {
                Id = "notary-2", FullName = "Julien Lambert", Province = "Namur",
                Languages = ["EN"], Email = "julien@example.test"
            }
        ]);
        using var cts = new CancellationTokenSource();

        var result = await CreateController(service).GetAllNotariesAsync(cts.Token);

        var ok = result as OkObjectResult;
        Assert.IsNotNull(ok);
        Assert.AreEqual(StatusCodes.Status200OK, ok.StatusCode);
        var notaries = ok.Value as List<NotaryResponseDto>;
        Assert.IsNotNull(notaries);
        Assert.AreEqual(2, notaries.Count);
        Assert.AreEqual("notary-1", notaries[0].Id);
        Assert.AreEqual("Claire Dubois", notaries[0].FullName);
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
        Assert.AreEqual("Namur", notaries[1].Province);
        Assert.AreEqual("julien@example.test", notaries[1].Email);
        Assert.IsNull(notaries[1].Street);
        Assert.IsNull(notaries[1].Number);
        Assert.IsNull(notaries[1].Box);
        Assert.IsNull(notaries[1].PostalCode);
        Assert.IsNull(notaries[1].City);
        Assert.IsNull(notaries[1].Description);
        CollectionAssert.AreEqual(new[] { "EN" }, notaries[1].Languages.ToArray());
        Assert.AreEqual(cts.Token, service.ReceivedToken);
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
    [DataRow("unexpected-cancellation")]
    public async Task GetAllReturnsGenericProblemWhenServiceFails(string failure)
    {
        const string internalMessage = "Internal database details must not be exposed";
        Exception exception = failure switch
        {
            "database" => new System.Data.DataException(internalMessage),
            "timeout" => new TimeoutException(internalMessage),
            "unexpected-cancellation" => new OperationCanceledException(internalMessage),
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

    private static NotariesController CreateController(INotariesService service) =>
        new(service, NullLogger<NotariesController>.Instance);

    private sealed class StubService(IReadOnlyList<Notary> notaries, Exception? exception = null)
        : INotariesService
    {
        public CancellationToken ReceivedToken { get; private set; }
        public int CallCount { get; private set; }

        public Task<IReadOnlyList<Notary>> GetAllNotariesAsync(CancellationToken cancellationToken = default)
        {
            ReceivedToken = cancellationToken;
            CallCount++;
            return exception is null
                ? Task.FromResult(notaries)
                : Task.FromException<IReadOnlyList<Notary>>(exception);
        }
    }
}
