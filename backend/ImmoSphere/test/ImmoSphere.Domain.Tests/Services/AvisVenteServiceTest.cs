using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class AvisVenteServiceTest
{
    private const string Acheteur = "identity-acheteur";
    private const string AutreUtilisateur = "identity-autre";
    private const int AcheteurId = 9;
    private const int VendeurId = 7;
    private const int VenteId = 1;
    private const int VenteAvecAvisId = 2;
    private const int VenteDUnAutreId = 3;
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 1, 10, 30, 0, TimeSpan.Zero);

    private FakeAvisVenteRepository _repository = null!;
    private AvisVenteService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _repository = new FakeAvisVenteRepository();
        _repository.AjouterVente(VenteId, Acheteur);
        _repository.AjouterVente(VenteAvecAvisId, Acheteur, avisExistant: true);
        _repository.AjouterVente(VenteDUnAutreId, AutreUtilisateur);
        _service = new AvisVenteService(_repository, new FixedTimeProvider(Maintenant));
    }

    [TestMethod]
    public async Task GetMesAchatsShouldReturnThePurchasesOfTheConnectedUser()
    {
        var achats = new List<AchatAvis> { new() { VenteId = VenteId } };
        _repository.Achats = achats;
        using var cancellation = new CancellationTokenSource();

        var resultat = await _service.GetMesAchatsAsync(Acheteur, cancellation.Token);

        Assert.AreSame(achats, resultat);
        Assert.AreEqual(Acheteur, _repository.ReceivedIdentityUserId);
        Assert.AreEqual(cancellation.Token, _repository.ReceivedToken);
    }

    // US 13.1 : l'avis publié est associé à la vente et au vendeur correspondant.
    [TestMethod]
    public async Task PublierShouldLinkTheReviewToTheSaleTheBuyerAndTheSeller()
    {
        AvisVente avis = await _service.PublierAsync(Acheteur, VenteId, 4, "  Très bon vendeur.  ");

        var ajoute = _repository.Ajoutes.Single();
        Assert.AreEqual(new NouvelAvisVente(VenteId, AcheteurId, VendeurId, 4, "Très bon vendeur.", Maintenant.UtcDateTime), ajoute);
        Assert.AreEqual(DateTimeKind.Utc, ajoute.DatePublication.Kind);
        Assert.AreEqual(4, avis.Note);
        Assert.AreEqual("Très bon vendeur.", avis.Commentaire);
    }

    [TestMethod]
    public async Task PublierShouldAcceptACommentOfExactlyTheMaximumLength()
    {
        string commentaire = new('a', AvisVente.CommentaireLongueurMax);

        await _service.PublierAsync(Acheteur, VenteId, RepartitionNote.NoteMax, $" {commentaire} ");

        Assert.AreEqual(commentaire, _repository.Ajoutes.Single().Commentaire);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(RepartitionNote.NoteMin - 1)]
    [DataRow(RepartitionNote.NoteMax + 1)]
    [DataRow(-3)]
    public async Task PublierWithAMissingOrOutOfRangeRatingShouldBeRefused(int? note)
    {
        await AssertRefusAsync(RegleAvisVente.NoteInvalide, () => _service.PublierAsync(Acheteur, VenteId, note, "Message"));
    }

    // US 13.1 : la publication est refusée si le champ message est vide.
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("\n\t ")]
    public async Task PublierWithAnEmptyCommentShouldBeRefused(string? commentaire)
    {
        await AssertRefusAsync(RegleAvisVente.CommentaireRequis, () => _service.PublierAsync(Acheteur, VenteId, 3, commentaire));
    }

    [TestMethod]
    public async Task PublierWithATooLongCommentShouldBeRefused()
    {
        string commentaire = new('a', AvisVente.CommentaireLongueurMax + 1);

        await AssertRefusAsync(RegleAvisVente.CommentaireTropLong, () => _service.PublierAsync(Acheteur, VenteId, 3, commentaire));
    }

    // US 13.1 : pas d'avis pour une vente à laquelle l'utilisateur n'a pas participé.
    [TestMethod]
    [DataRow(VenteDUnAutreId)]
    [DataRow(404)]
    public async Task PublierForASaleTheUserDidNotBuyShouldBeNotFound(int venteId)
    {
        var ex = await Assert.ThrowsExactlyAsync<VenteNotFoundException>(
            () => _service.PublierAsync(Acheteur, venteId, 5, "Message"));

        Assert.AreEqual(venteId, ex.VenteId);
        Assert.AreEqual(0, _repository.Ajoutes.Count);
    }

    [TestMethod]
    public async Task PublierWhenTheSaleAlreadyHasAReviewShouldBeAConflict()
    {
        await Assert.ThrowsExactlyAsync<AvisAlreadyExistsException>(
            () => _service.PublierAsync(Acheteur, VenteAvecAvisId, 5, "Encore un avis"));

        Assert.AreEqual(0, _repository.Ajoutes.Count);
    }

    [TestMethod]
    public async Task SupprimerShouldDeleteTheReviewOfTheSale()
    {
        await _service.SupprimerAsync(Acheteur, VenteAvecAvisId);

        Assert.AreEqual((VenteAvecAvisId, FakeAvisVenteRepository.AvisId(VenteAvecAvisId)), _repository.Supprimes.Single());
    }

    [TestMethod]
    public async Task SupprimerWithoutReviewShouldBeNotFound()
    {
        await Assert.ThrowsExactlyAsync<AvisNotFoundException>(() => _service.SupprimerAsync(Acheteur, VenteId));

        Assert.AreEqual(0, _repository.Supprimes.Count);
    }

    [TestMethod]
    public async Task SupprimerTheReviewOfAnotherUsersSaleShouldBeNotFound()
    {
        await Assert.ThrowsExactlyAsync<VenteNotFoundException>(() => _service.SupprimerAsync(Acheteur, VenteDUnAutreId));

        Assert.AreEqual(0, _repository.Supprimes.Count);
    }

    // US 13.2 : l'utilisateur peut publier un nouvel avis après avoir supprimé le précédent.
    [TestMethod]
    public async Task PublierAfterDeletingThePreviousReviewShouldSucceed()
    {
        await _service.SupprimerAsync(Acheteur, VenteAvecAvisId);

        await _service.PublierAsync(Acheteur, VenteAvecAvisId, 2, "Nouvel avis");

        Assert.AreEqual(VenteAvecAvisId, _repository.Ajoutes.Single().VenteId);
    }

    private static async Task AssertRefusAsync(RegleAvisVente regle, Func<Task> action)
    {
        var ex = await Assert.ThrowsExactlyAsync<AvisVenteInvalideException>(action);
        Assert.AreEqual(regle, ex.Regle);
    }

    /// <summary>Ventes en mémoire : une vente n'est trouvée que par son acheteur, comme en base.</summary>
    private sealed class FakeAvisVenteRepository : IAvisVenteRepository
    {
        private readonly Dictionary<int, (string Acheteur, int? AvisId)> _ventes = [];

        public IReadOnlyList<AchatAvis> Achats { get; set; } = [];
        public List<NouvelAvisVente> Ajoutes { get; } = [];
        public List<(int VenteId, int AvisId)> Supprimes { get; } = [];
        public string? ReceivedIdentityUserId { get; private set; }
        public CancellationToken ReceivedToken { get; private set; }

        public static int AvisId(int venteId) => venteId * 100;

        public void AjouterVente(int venteId, string acheteur, bool avisExistant = false) =>
            _ventes[venteId] = (acheteur, avisExistant ? AvisId(venteId) : null);

        public Task<IReadOnlyList<AchatAvis>> GetAchatsAsync(string identityUserId, CancellationToken cancellationToken = default)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedToken = cancellationToken;
            return Task.FromResult(Achats);
        }

        public Task<VenteAchetee?> FindVenteAcheteeAsync(string identityUserId, int venteId, CancellationToken cancellationToken = default)
        {
            VenteAchetee? vente = _ventes.TryGetValue(venteId, out var v) && v.Acheteur == identityUserId
                ? new VenteAchetee(venteId, AcheteurId, VendeurId, v.AvisId)
                : null;
            return Task.FromResult(vente);
        }

        public Task<AvisVente> AddAsync(NouvelAvisVente avis, CancellationToken cancellationToken = default)
        {
            Ajoutes.Add(avis);
            _ventes[avis.VenteId] = (_ventes[avis.VenteId].Acheteur, AvisId(avis.VenteId));
            return Task.FromResult(new AvisVente
            {
                Id = AvisId(avis.VenteId),
                Note = avis.Note,
                Commentaire = avis.Commentaire,
                DatePublication = avis.DatePublication,
            });
        }

        public Task DeleteAsync(int venteId, int avisId, CancellationToken cancellationToken = default)
        {
            Supprimes.Add((venteId, avisId));
            _ventes[venteId] = (_ventes[venteId].Acheteur, null);
            return Task.CompletedTask;
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset maintenant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => maintenant;
    }
}
