using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class AvisServiceTest
{
    private const int AgenceId = 33;

    [TestMethod]
    public async Task GetByAgenceShouldReturnRoundedAverageAndReviewCount()
    {
        // 5 + 4 + 5 = 14 sur 3 avis : 4,666… arrondi à 4,7.
        var avis = new StubAvisRepository(Statistiques(14 / 3.0, (5, 2), (4, 1)));
        var service = CreateService(avis);

        PageAvis page = await service.GetByAgenceAsync(AgenceId, 1, 10);

        Assert.AreEqual(4.7, page.Resume.NoteMoyenne);
        Assert.AreEqual(3, page.Resume.NombreAvis);
    }

    [TestMethod]
    public async Task GetByAgenceShouldReturnDistributionFromFiveToOneWithMissingLevelsAtZero()
    {
        var avis = new StubAvisRepository(Statistiques(3.5, (2, 1), (4, 1)));
        var service = CreateService(avis);

        PageAvis page = await service.GetByAgenceAsync(AgenceId, 1, 10);

        CollectionAssert.AreEqual(
            new[] { new RepartitionNote(5, 0), new RepartitionNote(4, 1), new RepartitionNote(3, 0), new RepartitionNote(2, 1), new RepartitionNote(1, 0) },
            page.Resume.Repartition.ToArray());
    }

    [TestMethod]
    public async Task GetByAgenceWithoutReviewsShouldReturnNullAverageAndEmptyPageWithoutQueryingReviews()
    {
        var avis = new StubAvisRepository(Statistiques(null));
        var service = CreateService(avis);

        PageAvis page = await service.GetByAgenceAsync(AgenceId, 1, 10);

        Assert.IsNull(page.Resume.NoteMoyenne);
        Assert.AreEqual(0, page.Resume.NombreAvis);
        CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0 }, page.Resume.Repartition.Select(r => r.Nombre).ToArray());
        Assert.AreEqual(0, page.Avis.Count);
        Assert.AreEqual(0, avis.PageCallCount);
    }

    [TestMethod]
    public async Task GetByAgenceShouldRequestTheReviewsOfTheAskedPage()
    {
        var expected = new List<AvisAgence> { Avis(11), Avis(12) };
        var avis = new StubAvisRepository(Statistiques(4.0, (4, 12)), expected);
        var service = CreateService(avis);
        using var cancellation = new CancellationTokenSource();

        PageAvis page = await service.GetByAgenceAsync(AgenceId, 2, 10, cancellation.Token);

        Assert.AreEqual(AgenceId, avis.ReceivedAgenceId);
        Assert.AreEqual(10, avis.ReceivedOffset);
        Assert.AreEqual(10, avis.ReceivedCount);
        Assert.AreEqual(cancellation.Token, avis.ReceivedToken);
        Assert.AreSame(expected, page.Avis);
        Assert.AreEqual(2, page.Page);
        Assert.AreEqual(10, page.TaillePage);
    }

    [TestMethod]
    public async Task GetByAgenceOnSinglePageShouldStartAtFirstReview()
    {
        var avis = new StubAvisRepository(Statistiques(4.0, (4, 3)), [Avis(1), Avis(2), Avis(3)]);
        var service = CreateService(avis);

        PageAvis page = await service.GetByAgenceAsync(AgenceId, 1, 10);

        Assert.AreEqual(0, avis.ReceivedOffset);
        Assert.AreEqual(3, page.Avis.Count);
    }

    [TestMethod]
    public async Task GetByAgenceBeyondLastPageShouldReturnEmptyReviewsAndSummaryWithoutQueryingReviews()
    {
        var avis = new StubAvisRepository(Statistiques(4.0, (4, 12)));
        var service = CreateService(avis);

        PageAvis page = await service.GetByAgenceAsync(AgenceId, 3, 10);

        Assert.AreEqual(0, page.Avis.Count);
        Assert.AreEqual(12, page.Resume.NombreAvis);
        Assert.AreEqual(3, page.Page);
        Assert.AreEqual(0, avis.PageCallCount);
    }

    [TestMethod]
    public async Task GetByAgenceOnLastPossiblePageShouldNotOverflow()
    {
        var avis = new StubAvisRepository(Statistiques(4.0, (4, 12)));
        var service = CreateService(avis);

        PageAvis page = await service.GetByAgenceAsync(AgenceId, int.MaxValue, PaginationAvis.TailleMax);

        Assert.AreEqual(0, page.Avis.Count);
        Assert.AreEqual(0, avis.PageCallCount);
    }

    [TestMethod]
    public async Task UnknownAgenceShouldThrowWithoutQueryingReviews()
    {
        var avis = new StubAvisRepository(Statistiques(4.0, (4, 1)));
        var service = CreateService(avis, agenceExists: false);

        var exception = await Assert.ThrowsExactlyAsync<AgenceNotFoundException>(
            () => service.GetByAgenceAsync(999, 1, 10));

        Assert.AreEqual(999, exception.AgenceId);
        Assert.AreEqual(0, avis.StatistiquesCallCount);
        Assert.AreEqual(0, avis.PageCallCount);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public async Task InvalidPageShouldThrowWithoutQueryingRepositories(int page)
    {
        var avis = new StubAvisRepository(Statistiques(4.0, (4, 1)));
        var agences = new StubAgenceRepository(exists: true);
        var service = new AvisService(avis, agences);

        var exception = await Assert.ThrowsExactlyAsync<PaginationAvisInvalideException>(
            () => service.GetByAgenceAsync(AgenceId, page, 10));

        Assert.AreEqual(ParametrePaginationAvis.Page, exception.Parametre);
        Assert.AreEqual(0, agences.ExistsCallCount);
        Assert.AreEqual(0, avis.StatistiquesCallCount);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-5)]
    [DataRow(PaginationAvis.TailleMax + 1)]
    public async Task InvalidPageSizeShouldThrowWithoutQueryingRepositories(int taillePage)
    {
        var avis = new StubAvisRepository(Statistiques(4.0, (4, 1)));
        var agences = new StubAgenceRepository(exists: true);
        var service = new AvisService(avis, agences);

        var exception = await Assert.ThrowsExactlyAsync<PaginationAvisInvalideException>(
            () => service.GetByAgenceAsync(AgenceId, 1, taillePage));

        Assert.AreEqual(ParametrePaginationAvis.TaillePage, exception.Parametre);
        Assert.AreEqual(0, agences.ExistsCallCount);
    }

    [TestMethod]
    public async Task PageSizeAtMaximumShouldBeAccepted()
    {
        var avis = new StubAvisRepository(Statistiques(4.0, (4, 1)), [Avis(1)]);
        var service = CreateService(avis);

        PageAvis page = await service.GetByAgenceAsync(AgenceId, 1, PaginationAvis.TailleMax);

        Assert.AreEqual(PaginationAvis.TailleMax, avis.ReceivedCount);
        Assert.AreEqual(PaginationAvis.TailleMax, page.TaillePage);
    }

    [TestMethod]
    public void PaginationDefaultsShouldMatchTheApiContract()
    {
        Assert.AreEqual(1, PaginationAvis.PageParDefaut);
        Assert.AreEqual(10, PaginationAvis.TailleParDefaut);
    }

    private static AvisService CreateService(StubAvisRepository avis, bool agenceExists = true) =>
        new(avis, new StubAgenceRepository(agenceExists));

    private static StatistiquesAvis Statistiques(double? moyenne, params (int Note, int Nombre)[] repartition) =>
        new(moyenne, repartition.Select(r => new RepartitionNote(r.Note, r.Nombre)).ToList());

    private static AvisAgence Avis(int id) => new()
    {
        Id = id,
        NomAuteur = "Marie D.",
        Note = 4,
        Commentaire = $"Avis {id}",
        DatePublication = new DateTime(2026, 9, 15, 9, 30, 0, DateTimeKind.Utc),
    };

    private sealed class StubAvisRepository : IAvisRepository
    {
        private readonly StatistiquesAvis _statistiques;
        private readonly IReadOnlyList<AvisAgence> _page;

        public StubAvisRepository(StatistiquesAvis statistiques, IReadOnlyList<AvisAgence>? page = null)
        {
            _statistiques = statistiques;
            _page = page ?? [];
        }

        public int StatistiquesCallCount { get; private set; }
        public int PageCallCount { get; private set; }
        public int? ReceivedAgenceId { get; private set; }
        public int? ReceivedOffset { get; private set; }
        public int? ReceivedCount { get; private set; }
        public CancellationToken ReceivedToken { get; private set; }

        public Task<StatistiquesAvis> GetStatistiquesByAgenceAsync(int agenceId, CancellationToken cancellationToken = default)
        {
            StatistiquesCallCount++;
            return Task.FromResult(_statistiques);
        }

        public Task<IReadOnlyList<AvisAgence>> GetPageByAgenceAsync(
            int agenceId,
            int offset,
            int count,
            CancellationToken cancellationToken = default)
        {
            PageCallCount++;
            ReceivedAgenceId = agenceId;
            ReceivedOffset = offset;
            ReceivedCount = count;
            ReceivedToken = cancellationToken;
            return Task.FromResult(_page);
        }

        public Task<StatistiquesAvis> GetStatistiquesByUtilisateurAsync(
            int utilisateurId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<AvisAgence>> GetPageByUtilisateurAsync(
            int utilisateurId,
            int offset,
            int count,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<VendeurBien?> FindVendeurDuBienPublieAsync(int bienId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class StubAgenceRepository : IAgenceRepository
    {
        private readonly bool _exists;

        public StubAgenceRepository(bool exists)
        {
            _exists = exists;
        }

        public int ExistsCallCount { get; private set; }

        public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        {
            ExistsCallCount++;
            return Task.FromResult(_exists);
        }

        public Task<int> CountAsync(AgenceRecherche recherche, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IList<Agence>> SearchAsync(
            AgenceRecherche recherche,
            int offset,
            int count,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Agence?> FindByIdAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
