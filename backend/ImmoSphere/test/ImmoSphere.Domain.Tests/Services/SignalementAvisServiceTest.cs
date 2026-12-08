using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Tests métier du service partagé de signalement d'avis (US 9.3 et US 23.2).</summary>
[TestClass]
public sealed class SignalementAvisServiceTest
{
    private const string ClientIdentityId = "identity-client";
    private const string ManagerIdentityId = "identity-manager";
    private const string SecondManagerIdentityId = "identity-manager-2";
    private const int AgenceId = 10;
    private const int AutreAgenceId = 20;
    private const int ClientId = 100;
    private const int AuteurAvisId = 101;
    private const int ManagerId = 200;
    private const int SecondManagerId = 201;
    private const int AvisId = 42;

    private static readonly DateTime NowUtc = new(2026, 12, 5, 18, 0, 0, DateTimeKind.Utc);

    private StubSignalementAvisRepository _signalementRepo = null!;
    private StubGestionAgenceRepository _gestionRepo = null!;
    private SignalementAvisService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _signalementRepo = new StubSignalementAvisRepository();
        _signalementRepo.Utilisateurs[ClientIdentityId] = ClientId;
        _signalementRepo.Utilisateurs[ManagerIdentityId] = ManagerId;
        _signalementRepo.Utilisateurs[SecondManagerIdentityId] = SecondManagerId;
        _signalementRepo.Avis[AvisId] = new CibleSignalementAvis(AvisId, AuteurAvisId, AgenceId);

        _gestionRepo = new StubGestionAgenceRepository
        {
            Utilisateurs =
            {
                [ManagerIdentityId] = new GestionnaireAgence(EstGestionnaire: true, AgenceId: AgenceId),
                [SecondManagerIdentityId] = new GestionnaireAgence(EstGestionnaire: true, AgenceId: AgenceId),
                [ClientIdentityId] = new GestionnaireAgence(EstGestionnaire: false, AgenceId: null),
            },
        };

        _service = new SignalementAvisService(_signalementRepo, _gestionRepo, new FixedTimeProvider(NowUtc));
    }

    [TestMethod]
    [DataRow(ReferentielSignalementAvis.MotifProposInappropries)]
    [DataRow(ReferentielSignalementAvis.MotifFaussesInformations)]
    [DataRow(ReferentielSignalementAvis.MotifSpam)]
    [DataRow(ReferentielSignalementAvis.MotifDonneesPersonnelles)]
    [DataRow(ReferentielSignalementAvis.MotifHorsSujet)]
    [DataRow(ReferentielSignalementAvis.MotifAutre)]
    public async Task SignalerPublicShouldSucceedForEveryValidReason(string motif)
    {
        var resultat = await _service.SignalerPublicAsync(ClientIdentityId, AvisId, $" {motif.ToLowerInvariant()} ", "  Contenu problématique  ");

        Assert.AreEqual(AvisId, resultat.AvisId);
        Assert.AreEqual(motif, resultat.Motif);
        Assert.AreEqual("Contenu problématique", resultat.Commentaire);
        Assert.AreEqual(NowUtc, resultat.DateSignalement);
        Assert.AreEqual(ReferentielSignalementAvis.StatutEnAttente, resultat.Statut);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public async Task SignalerPublicShouldRejectMissingReason(string? motif)
    {
        var ex = await Assert.ThrowsExactlyAsync<SignalementAvisInvalideException>(
            () => _service.SignalerPublicAsync(ClientIdentityId, AvisId, motif, null));

        Assert.AreEqual(RegleSignalementAvis.MotifRequis, ex.Regle);
    }

    [TestMethod]
    public async Task SignalerPublicShouldRejectUnknownReason()
    {
        var ex = await Assert.ThrowsExactlyAsync<SignalementAvisInvalideException>(
            () => _service.SignalerPublicAsync(ClientIdentityId, AvisId, "UNKNOWN_REASON", null));

        Assert.AreEqual(RegleSignalementAvis.MotifInconnu, ex.Regle);
    }

    [TestMethod]
    public async Task SignalerPublicShouldRejectCommentExceeding500Characters()
    {
        string tropLong = new('a', ReferentielSignalementAvis.LongueurMaxCommentaire + 1);

        var ex = await Assert.ThrowsExactlyAsync<SignalementAvisInvalideException>(
            () => _service.SignalerPublicAsync(ClientIdentityId, AvisId, ReferentielSignalementAvis.MotifSpam, tropLong));

        Assert.AreEqual(RegleSignalementAvis.CommentaireTropLong, ex.Regle);
    }

    [TestMethod]
    public async Task SignalerPublicShouldNormalizeBlankCommentToNull()
    {
        var resultat = await _service.SignalerPublicAsync(ClientIdentityId, AvisId, ReferentielSignalementAvis.MotifSpam, "   ");

        Assert.IsNull(resultat.Commentaire);
    }

    [TestMethod]
    public async Task SignalerPublicShouldRejectNonExistentReview()
    {
        await Assert.ThrowsExactlyAsync<AvisSignalementIntrouvableException>(
            () => _service.SignalerPublicAsync(ClientIdentityId, 9999, ReferentielSignalementAvis.MotifSpam, null));
    }

    [TestMethod]
    public async Task SignalerPublicShouldRejectOwnReview()
    {
        _signalementRepo.Avis[AvisId] = new CibleSignalementAvis(AvisId, ClientId, AgenceId);

        await Assert.ThrowsExactlyAsync<SignalementPropreAvisException>(
            () => _service.SignalerPublicAsync(ClientIdentityId, AvisId, ReferentielSignalementAvis.MotifAutre, null));
    }

    [TestMethod]
    public async Task SignalerPublicShouldRejectDuplicateBySameUser()
    {
        await _service.SignalerPublicAsync(ClientIdentityId, AvisId, ReferentielSignalementAvis.MotifSpam, null);

        await Assert.ThrowsExactlyAsync<AvisDejaSignaleException>(
            () => _service.SignalerPublicAsync(ClientIdentityId, AvisId, ReferentielSignalementAvis.MotifAutre, null));
    }

    [TestMethod]
    public async Task SignalerParAgenceShouldSucceedForManagerOfAgency()
    {
        var resultat = await _service.SignalerParAgenceAsync(
            ManagerIdentityId,
            AvisId,
            ReferentielSignalementAvis.MotifFaussesInformations,
            "Cet acheteur n'est jamais passé par notre agence.");

        Assert.AreEqual(AvisId, resultat.AvisId);
        Assert.AreEqual(ReferentielSignalementAvis.MotifFaussesInformations, resultat.Motif);
        Assert.AreEqual(ReferentielSignalementAvis.StatutEnAttente, resultat.Statut);
    }

    [TestMethod]
    public async Task SignalerParAgenceShouldRejectNonManager()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.SignalerParAgenceAsync(ClientIdentityId, AvisId, ReferentielSignalementAvis.MotifSpam, null));
    }

    [TestMethod]
    public async Task SignalerParAgenceShouldReturnNotFoundForReviewOfAnotherAgency()
    {
        _signalementRepo.Avis[AvisId] = new CibleSignalementAvis(AvisId, AuteurAvisId, AutreAgenceId);

        await Assert.ThrowsExactlyAsync<AvisSignalementIntrouvableException>(
            () => _service.SignalerParAgenceAsync(ManagerIdentityId, AvisId, ReferentielSignalementAvis.MotifSpam, null));
    }

    [TestMethod]
    public async Task SignalerParAgenceShouldRejectDuplicateBySameManagerAndAllowSecondManager()
    {
        await _service.SignalerParAgenceAsync(ManagerIdentityId, AvisId, ReferentielSignalementAvis.MotifSpam, null);

        await Assert.ThrowsExactlyAsync<AvisDejaSignaleException>(
            () => _service.SignalerParAgenceAsync(ManagerIdentityId, AvisId, ReferentielSignalementAvis.MotifAutre, null));

        var second = await _service.SignalerParAgenceAsync(
            SecondManagerIdentityId,
            AvisId,
            ReferentielSignalementAvis.MotifProposInappropries,
            null);

        Assert.AreEqual(AvisId, second.AvisId);
        Assert.AreEqual(2, _signalementRepo.Crees.Count);
    }

    [TestMethod]
    public async Task GetAvisSignalesParUtilisateurShouldReturnEmptyForAnonymousAndOnlyOwnForConnectedUser()
    {
        await _service.SignalerPublicAsync(ClientIdentityId, AvisId, ReferentielSignalementAvis.MotifSpam, null);

        var anonyme = await _service.GetAvisSignalesParUtilisateurAsync(null, [AvisId]);
        var client = await _service.GetAvisSignalesParUtilisateurAsync(ClientIdentityId, [AvisId, 99]);
        var manager = await _service.GetAvisSignalesParUtilisateurAsync(ManagerIdentityId, [AvisId]);

        Assert.AreEqual(0, anonyme.Count);
        CollectionAssert.AreEqual(new[] { AvisId }, client.ToArray());
        Assert.AreEqual(0, manager.Count);
    }

    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
    }

    private sealed class StubSignalementAvisRepository : ISignalementAvisRepository
    {
        public Dictionary<string, int> Utilisateurs { get; } = [];
        public Dictionary<int, CibleSignalementAvis> Avis { get; } = [];
        public List<(int AvisId, int AuteurId, SignalementAvis Signalement)> Crees { get; } = [];

        public Task<int?> FindUtilisateurIdAsync(string identityUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Utilisateurs.TryGetValue(identityUserId, out int id) ? (int?)id : null);

        public Task<CibleSignalementAvis?> FindAvisPublicAsync(int avisId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Avis.TryGetValue(avisId, out var cible) ? cible : null);

        public Task<bool> ExisteAsync(int avisId, int auteurSignalementId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Crees.Any(c => c.AvisId == avisId && c.AuteurId == auteurSignalementId));

        public Task<SignalementAvis> CreerAsync(
            int avisId,
            int auteurSignalementId,
            string motif,
            string? commentaire,
            DateTime dateSignalementUtc,
            CancellationToken cancellationToken = default)
        {
            if (Crees.Any(c => c.AvisId == avisId && c.AuteurId == auteurSignalementId))
            {
                throw new AvisDejaSignaleException(avisId);
            }

            var signalement = new SignalementAvis(
                Crees.Count + 1,
                avisId,
                motif,
                commentaire,
                dateSignalementUtc,
                ReferentielSignalementAvis.StatutEnAttente);
            Crees.Add((avisId, auteurSignalementId, signalement));
            return Task.FromResult(signalement);
        }

        public Task<IReadOnlySet<int>> GetAvisSignalesParUtilisateurAsync(
            int auteurSignalementId,
            IReadOnlyCollection<int> avisIds,
            CancellationToken cancellationToken = default)
        {
            IReadOnlySet<int> result = Crees
                .Where(c => c.AuteurId == auteurSignalementId && avisIds.Contains(c.AvisId))
                .Select(c => c.AvisId)
                .ToHashSet();
            return Task.FromResult(result);
        }
    }

    private sealed class StubGestionAgenceRepository : IGestionAgenceRepository
    {
        public Dictionary<string, GestionnaireAgence> Utilisateurs { get; } = [];

        public Task<GestionnaireAgence?> FindGestionnaireAsync(string identityUserId, CancellationToken cancellationToken) =>
            Task.FromResult(Utilisateurs.TryGetValue(identityUserId, out var u) ? u : null);

        public Task<ProfilGestionAgence?> GetProfilAsync(int agenceId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> UpdateProfilAsync(int agenceId, ModificationProfilAgence modification, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<string?> ReplaceLogoAsync(int agenceId, string? chemin, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
