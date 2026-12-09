using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>Tests repositories EF Core pour UC 32 (utilisateurs & expiration suspension), UC 33 (retrait annonce) et UC 34 (recalcul moyenne avis).</summary>
[TestClass]
public sealed class ModerationAdminRepositoryTest
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public async Task UsersRepositoryShouldFilterSortPaginateAndExpireTemporarySuspensionAutomatically()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new ModerationUtilisateursRepository(db);
        var verifRepo = new VerificationSuspensionRepository(db);

        // Suspension temporaire de 5 jours pour Lucas (id 2).
        var (resSusp, _, susp) = await repo.SuspendreAsync(
            2, 1, TypeSuspension.Temporaire, "Spam répété", NowUtc, NowUtc.AddDays(5), CancellationToken.None);
        Assert.AreEqual(ResultatSuspensionUtilisateur.Suspendu, resSusp);
        Assert.IsNotNull(susp);

        // Tant que la date de fin n'est pas atteinte, Lucas est bloqué et apparaît dans le filtre "suspendus".
        Assert.IsNotNull(await verifRepo.GetActiveByEmailAsync("lucas@example.test", NowUtc.AddDays(2)));
        Assert.IsNotNull(await verifRepo.GetActiveByIdentityUserIdAsync("id-client", NowUtc.AddDays(2)));

        var pageSuspendus = await repo.ListAsync(
            new RechercheUtilisateursAdmin(null, FiltreStatutUtilisateur.Suspendus, FiltreSignalementUtilisateur.Tous, null, TriUtilisateurAdmin.Recents, 1, 10),
            NowUtc.AddDays(2));
        Assert.AreEqual(1, pageSuspendus.Total);
        Assert.AreEqual(StatutCompteAdmin.SuspenduTemporairement, pageSuspendus.Elements[0].StatutCompte);

        // Après la date de fin (J+6), la suspension prend fin automatiquement à la lecture sans tâche planifiée.
        Assert.IsNull(await verifRepo.GetActiveByEmailAsync("lucas@example.test", NowUtc.AddDays(6)));
        var detailAfterExpiry = await repo.GetDetailAsync(2, NowUtc.AddDays(6));
        Assert.IsNotNull(detailAfterExpiry);
        Assert.AreEqual(StatutCompteAdmin.Actif, detailAfterExpiry.StatutCompte);
        Assert.IsNull(detailAfterExpiry.SuspensionActive);

        // Un administrateur ne peut pas être suspendu.
        var (resAdmin, _, _) = await repo.SuspendreAsync(
            1, 1, TypeSuspension.Definitive, "Test", NowUtc, null);
        Assert.AreEqual(ResultatSuspensionUtilisateur.AdministrateurInterdit, resAdmin);

        // Réactivation manuelle avant échéance lève la suspension en conservant toutes les données.
        var (resReact, _) = await repo.ReactiverAsync(2, 1, NowUtc.AddDays(1));
        Assert.AreEqual(ResultatReactivationUtilisateur.Reactive, resReact);
        Assert.IsNull(await verifRepo.GetActiveByIdentityUserIdAsync("id-client", NowUtc.AddDays(2)));
    }

    [TestMethod]
    public async Task ListingsRepositoryShouldRemoveListingHideFromPublicAndRejectDuplicate()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new ModerationAnnoncesRepository(db);

        var pageAvant = await repo.ListAsync(new RechercheAnnoncesSignalees(null, StatutAnnonceModeration.AExaminer, 1, 10));
        Assert.AreEqual(1, pageAvant.Total);
        Assert.AreEqual(PrioriteModeration.Haute, pageAvant.Elements[0].Priorite);

        var sortie = await repo.RetirerAnnonceAsync(100, 1, "Annonce trompeuse", NowUtc);
        Assert.AreEqual(ResultatRetraitAnnonce.Retiree, sortie.Resultat);
        Assert.AreEqual("Annonce trompeuse", sortie.Decision?.Motif);

        // L'annonce retirée n'est plus en statut Publiee et reste tracée dans l'onglet Retirées.
        var bien = await db.Biens.AsNoTracking().SingleAsync(b => b.Id == 100);
        Assert.AreEqual(StatutAnnonce.RetireeParModeration, bien.StatutPublication);

        var pageRetirees = await repo.ListAsync(new RechercheAnnoncesSignalees(null, StatutAnnonceModeration.Retiree, 1, 10));
        Assert.AreEqual(1, pageRetirees.Total);
        Assert.AreEqual(0, pageRetirees.Compteurs.AExaminer);
        Assert.AreEqual(1, pageRetirees.Compteurs.Retirees);

        // Un second retrait concurrent renvoie DejaRetiree avec la décision enregistrée.
        var second = await repo.RetirerAnnonceAsync(100, 1, "Autre motif", NowUtc.AddMinutes(5));
        Assert.AreEqual(ResultatRetraitAnnonce.DejaRetiree, second.Resultat);
        Assert.AreEqual("Annonce trompeuse", second.Decision?.Motif);
    }

    [TestMethod]
    public async Task ReviewsRepositoryShouldDeleteReviewRecalculateAverageAndArchiveDecision()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new ModerationAvisRepository(db);

        var pageAvant = await repo.ListAsync(new RechercheAvisSignales(null, StatutAvisModeration.AExaminer, 1, 10));
        Assert.AreEqual(1, pageAvant.Total);
        Assert.AreEqual(PrioriteModeration.Haute, pageAvant.Elements[0].Priorite);

        // Deux avis sur l'agence : 1 étoile (id 200, signalé) et 5 étoiles (id 201) -> moyenne initiale = 3.0.
        var sortie = await repo.SupprimerAvisAsync(200, 1, "Propos diffamatoires", NowUtc);
        Assert.AreEqual(ResultatSuppressionAvisStatut.Supprime, sortie.Statut);
        Assert.AreEqual(5.0, sortie.NouvelleNoteMoyenne);
        Assert.AreEqual(1, sortie.NouveauNombreAvis);
        Assert.IsFalse(await db.Avis.AnyAsync(a => a.Id == 200));

        // L'avis apparaît dans l'onglet Supprimés et une seconde tentative renvoie DejaSupprime.
        var pageSupprimes = await repo.ListAsync(new RechercheAvisSignales(null, StatutAvisModeration.Supprime, 1, 10));
        Assert.AreEqual(1, pageSupprimes.Total);

        var second = await repo.SupprimerAvisAsync(200, 1, "Doublon", NowUtc.AddMinutes(2));
        Assert.AreEqual(ResultatSuppressionAvisStatut.DejaSupprime, second.Statut);
        Assert.AreEqual("Propos diffamatoires", second.Decision?.Motif);
    }

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"moderation-admin-{Guid.NewGuid()}")
            .Options;
        var db = new ApplicationDbContext(options);

        db.Roles.AddRange(
            new IdentityRole { Id = "r-admin", Name = RoleNames.Administrateur, NormalizedName = RoleNames.Administrateur.ToUpperInvariant() },
            new IdentityRole { Id = "r-client", Name = RoleNames.Client, NormalizedName = RoleNames.Client.ToUpperInvariant() },
            new IdentityRole { Id = "r-agent", Name = RoleNames.AgentImmobilier, NormalizedName = RoleNames.AgentImmobilier.ToUpperInvariant() });

        db.Users.AddRange(
            new ApplicationUser { Id = "id-admin", UserName = "admin@example.test", Email = "admin@example.test", NormalizedEmail = "ADMIN@EXAMPLE.TEST" },
            new ApplicationUser { Id = "id-client", UserName = "lucas@example.test", Email = "lucas@example.test", NormalizedEmail = "LUCAS@EXAMPLE.TEST" },
            new ApplicationUser { Id = "id-agent", UserName = "sophie@example.test", Email = "sophie@example.test", NormalizedEmail = "SOPHIE@EXAMPLE.TEST" });

        db.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = "id-admin", RoleId = "r-admin" },
            new IdentityUserRole<string> { UserId = "id-client", RoleId = "r-client" },
            new IdentityUserRole<string> { UserId = "id-agent", RoleId = "r-agent" });

        db.Agences.Add(new AgenceEntity { Id = 10, Nom = "Horizon Immo Liège" });

        db.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = 1, IdentityUserId = "id-admin", Prenom = "Camille", Nom = "Moreau", DateInscription = NowUtc.UtcDateTime.AddDays(-100) },
            new UtilisateurEntity { Id = 2, IdentityUserId = "id-client", Prenom = "Lucas", Nom = "Martin", DateInscription = NowUtc.UtcDateTime.AddDays(-20) },
            new UtilisateurEntity { Id = 3, IdentityUserId = "id-agent", Prenom = "Sophie", Nom = "Lambert", AgenceId = 10, DateInscription = NowUtc.UtcDateTime.AddDays(-50) });

        db.Biens.Add(new BienEntity
        {
            Id = 100,
            Titre = "Maison contemporaine",
            Localite = "Liège",
            CodePostal = "4000",
            AnnonceurId = 2,
            StatutPublication = StatutAnnonce.Publiee,
        });

        db.SignalementsBiens.AddRange(
            new SignalementBienEntity { Id = 1, BienId = 100, AuteurId = 3, Motif = "MISLEADING_CONTENT", DateSignalement = NowUtc.UtcDateTime.AddHours(-2), Statut = ReglesModerationAdmin.StatutSignalementEnAttente },
            new SignalementBienEntity { Id = 2, BienId = 100, AuteurId = 1, Motif = "MISLEADING_CONTENT", DateSignalement = NowUtc.UtcDateTime.AddHours(-1), Statut = ReglesModerationAdmin.StatutSignalementEnAttente });

        db.Avis.AddRange(
            new AvisEntity { Id = 200, AuteurId = 2, UtilisateurEvalueId = 3, NbEtoiles = 1, Libelle = "Avis contesté", DatePublication = NowUtc.UtcDateTime.AddDays(-2) },
            new AvisEntity { Id = 201, AuteurId = 2, UtilisateurEvalueId = 3, NbEtoiles = 5, Libelle = "Très bon suivi", DatePublication = NowUtc.UtcDateTime.AddDays(-1) });

        db.SignalementsAvis.AddRange(
            new SignalementAvisEntity { Id = 1, AvisId = 200, AuteurId = 3, Motif = ReferentielSignalementAvis.MotifFaussesInformations, DateSignalement = NowUtc.UtcDateTime.AddHours(-3), Statut = ReferentielSignalementAvis.StatutEnAttente },
            new SignalementAvisEntity { Id = 2, AvisId = 200, AuteurId = 1, Motif = ReferentielSignalementAvis.MotifProposInappropries, DateSignalement = NowUtc.UtcDateTime.AddHours(-1), Statut = ReferentielSignalementAvis.StatutEnAttente });

        await db.SaveChangesAsync();
        return db;
    }
}
