using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Avis du vendeur d'un bien (UC9, page d'un bien) : mêmes règles que pour l'agence, lues pour le vendeur.</summary>
[TestClass]
public sealed class AvisServiceBienTest
{
    private const int BienId = 2;
    private const int VendeurId = 8;

    [TestMethod]
    public async Task GetByBienShouldReadTheReviewsOfTheSellerWhoPublishedTheProperty()
    {
        var expected = new List<AvisAgence> { Avis(26), Avis(25) };
        var repository = new FakeAvisRepository(new VendeurBien(VendeurId), Statistiques(14 / 3.0, (5, 2), (4, 1)), expected);

        PageAvis page = await CreateService(repository).GetByBienAsync(BienId, 1, 10);

        Assert.AreEqual(BienId, repository.ReceivedBienId);
        CollectionAssert.AreEqual(new[] { VendeurId, VendeurId }, repository.ReceivedUtilisateurIds.ToArray());
        Assert.AreSame(expected, page.Avis);
    }

    [TestMethod]
    public async Task GetByBienShouldReturnRoundedAverageCountAndDistributionFromFiveToOne()
    {
        // 5 + 5 + 4 = 14 sur 3 avis : 4,666… arrondi à 4,7.
        var repository = new FakeAvisRepository(new VendeurBien(VendeurId), Statistiques(14 / 3.0, (5, 2), (4, 1)));

        PageAvis page = await CreateService(repository).GetByBienAsync(BienId, 1, 10);

        Assert.AreEqual(4.7, page.Resume.NoteMoyenne);
        Assert.AreEqual(3, page.Resume.NombreAvis);
        CollectionAssert.AreEqual(new[] { 5, 4, 3, 2, 1 }, page.Resume.Repartition.Select(r => r.Note).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 1, 0, 0, 0 }, page.Resume.Repartition.Select(r => r.Nombre).ToArray());
    }

    [TestMethod]
    public async Task GetByBienShouldRequestTheOffsetOfTheAskedPage()
    {
        var repository = new FakeAvisRepository(new VendeurBien(VendeurId), Statistiques(4.0, (4, 12)));

        PageAvis page = await CreateService(repository).GetByBienAsync(BienId, 2, 5);

        Assert.AreEqual(5, repository.ReceivedOffset);
        Assert.AreEqual(5, repository.ReceivedCount);
        Assert.AreEqual(2, page.Page);
        Assert.AreEqual(5, page.TaillePage);
    }

    [TestMethod]
    public async Task GetByBienBeyondTheLastPageShouldNotQueryTheReviews()
    {
        var repository = new FakeAvisRepository(new VendeurBien(VendeurId), Statistiques(4.0, (4, 3)));

        PageAvis page = await CreateService(repository).GetByBienAsync(BienId, 2, 10);

        Assert.AreEqual(0, page.Avis.Count);
        Assert.AreEqual(0, repository.PageCallCount);
        Assert.AreEqual(3, page.Resume.NombreAvis);
    }

    // US 9.2 : sans avis, aucune note n'a encore été attribuée (moyenne null).
    [TestMethod]
    public async Task GetByBienWhenTheSellerHasNoReviewShouldReturnNoRating()
    {
        var repository = new FakeAvisRepository(new VendeurBien(VendeurId), Statistiques(null));

        PageAvis page = await CreateService(repository).GetByBienAsync(BienId, 1, 10);

        Assert.IsNull(page.Resume.NoteMoyenne);
        Assert.AreEqual(0, page.Resume.NombreAvis);
        Assert.AreEqual(0, page.Avis.Count);
    }

    [TestMethod]
    public async Task GetByBienWithoutPublisherShouldReturnNoRatingWithoutReadingReviews()
    {
        var repository = new FakeAvisRepository(new VendeurBien(null), Statistiques(4.0, (4, 1)));

        PageAvis page = await CreateService(repository).GetByBienAsync(BienId, 1, 10);

        Assert.IsNull(page.Resume.NoteMoyenne);
        Assert.AreEqual(0, page.Resume.NombreAvis);
        CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0 }, page.Resume.Repartition.Select(r => r.Nombre).ToArray());
        Assert.AreEqual(0, repository.ReceivedUtilisateurIds.Count);
    }

    [TestMethod]
    public async Task GetByBienForUnknownOrUnpublishedPropertyShouldThrowNotFound()
    {
        var repository = new FakeAvisRepository(vendeur: null, Statistiques(null));

        var ex = await Assert.ThrowsExactlyAsync<BienNotFoundException>(
            () => CreateService(repository).GetByBienAsync(BienId, 1, 10));

        Assert.AreEqual(BienId, ex.BienId);
        Assert.AreEqual(0, repository.ReceivedUtilisateurIds.Count);
    }

    [TestMethod]
    [DataRow(0, 10, ParametrePaginationAvis.Page)]
    [DataRow(-1, 10, ParametrePaginationAvis.Page)]
    [DataRow(1, 0, ParametrePaginationAvis.TaillePage)]
    [DataRow(1, 51, ParametrePaginationAvis.TaillePage)]
    public async Task GetByBienWithInvalidPaginationShouldThrowBeforeReadingTheProperty(
        int page,
        int taillePage,
        ParametrePaginationAvis parametre)
    {
        var repository = new FakeAvisRepository(new VendeurBien(VendeurId), Statistiques(null));

        var ex = await Assert.ThrowsExactlyAsync<PaginationAvisInvalideException>(
            () => CreateService(repository).GetByBienAsync(BienId, page, taillePage));

        Assert.AreEqual(parametre, ex.Parametre);
        Assert.IsNull(repository.ReceivedBienId);
    }

    private static AvisService CreateService(IAvisRepository repository) => new(repository, new UnusedAgenceRepository());

    private static StatistiquesAvis Statistiques(double? moyenne, params (int Note, int Nombre)[] repartition) =>
        new(moyenne, repartition.Select(r => new RepartitionNote(r.Note, r.Nombre)).ToList());

    private static AvisAgence Avis(int id) => new()
    {
        Id = id,
        NomAuteur = "John D.",
        Note = 5,
        Commentaire = $"Avis {id}",
        DatePublication = new DateTime(2026, 9, 15, 9, 30, 0, DateTimeKind.Utc),
    };

    /// <summary>Repository en mémoire : renvoie les valeurs données et retient les paramètres reçus.</summary>
    private sealed class FakeAvisRepository(
        VendeurBien? vendeur,
        StatistiquesAvis statistiques,
        IReadOnlyList<AvisAgence>? page = null) : IAvisRepository
    {
        public int? ReceivedBienId { get; private set; }
        public List<int> ReceivedUtilisateurIds { get; } = [];
        public int? ReceivedOffset { get; private set; }
        public int? ReceivedCount { get; private set; }
        public int PageCallCount { get; private set; }

        public Task<VendeurBien?> FindVendeurDuBienPublieAsync(int bienId, CancellationToken cancellationToken = default)
        {
            ReceivedBienId = bienId;
            return Task.FromResult(vendeur);
        }

        public Task<StatistiquesAvis> GetStatistiquesByUtilisateurAsync(int utilisateurId, CancellationToken cancellationToken = default)
        {
            ReceivedUtilisateurIds.Add(utilisateurId);
            return Task.FromResult(statistiques);
        }

        public Task<IReadOnlyList<AvisAgence>> GetPageByUtilisateurAsync(
            int utilisateurId,
            int offset,
            int count,
            CancellationToken cancellationToken = default)
        {
            PageCallCount++;
            ReceivedUtilisateurIds.Add(utilisateurId);
            ReceivedOffset = offset;
            ReceivedCount = count;
            return Task.FromResult(page ?? []);
        }

        public Task<StatistiquesAvis> GetStatistiquesByAgenceAsync(int agenceId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<AvisAgence>> GetPageByAgenceAsync(
            int agenceId,
            int offset,
            int count,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    /// <summary>Le service ne doit jamais consulter les agences pour un bien.</summary>
    private sealed class UnusedAgenceRepository : IAgenceRepository
    {
        public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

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
