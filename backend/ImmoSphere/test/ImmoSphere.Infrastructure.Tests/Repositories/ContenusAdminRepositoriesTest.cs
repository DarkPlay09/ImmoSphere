using System.Text;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Core.ConditionsUtilisation;
using ImmoSphere.Domain.Core.Faq;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>
/// Tests repositories EF Core du lot E : demandes pro (UC 39), FAQ multilingue (UC 38),
/// conditions d'utilisation (UC 36) et tableau de bord administrateur.
/// </summary>
[TestClass]
public sealed class ContenusAdminRepositoriesTest
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task OnlyAcceptedAgencyRequestsGrantManagementAccess(bool accepted)
    {
        await using var db = await CreateSeededContextAsync();
        var request = await db.DemandesCreationAgence.SingleAsync();
        request.ConditionsAccepteesUtc = NowUtc.UtcDateTime;
        request.NumeroBce = "0999999922";
        request.Email = "contact@example.test";
        var user = await db.Utilisateurs.SingleAsync(u => u.Id == request.UtilisateurId);
        db.Roles.AddRange(new IdentityRole(RoleNames.AgentImmobilier) { Id = "agent" },
            new IdentityRole(RoleNames.AgentGestionnaire) { Id = "manager" });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = user.IdentityUserId, RoleId = "agent" });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var repo = new DemandesProRepository(db);
        var reference = new ReferenceDemandePro(TypeDemandePro.CreationAgence, "10");
        var decision = new DecisionDemandePro(accepted ? StatutDemandePro.Acceptee : StatutDemandePro.Refusee,
            accepted ? null : "Refus", NowUtc);
        await repo.DeciderAsync(reference, 1, decision);
        db.ChangeTracker.Clear();
        var replay = await repo.DeciderAsync(reference, 1, decision);
        Assert.AreEqual(ResultatDecisionDemandePro.DejaTraitee, replay.Resultat);
        var profile = await db.Utilisateurs.Include(u => u.Agence).SingleAsync(u => u.Id == user.Id);
        Assert.AreEqual(accepted, profile.AgenceId.HasValue);
        Assert.AreEqual(accepted, await db.UserRoles.AnyAsync(r => r.UserId == user.IdentityUserId && r.RoleId == "manager"));
        Assert.AreEqual(accepted ? 1 : 0, await db.Agences.CountAsync());
        Assert.AreEqual(accepted, await db.AgencesAdministrateurs.AnyAsync(a =>
            a.UtilisateurId == user.Id && a.AgenceId == profile.AgenceId));
        if (!accepted) return;
        Assert.AreEqual(request.NumeroBce, profile.NumeroEntreprise);
        Assert.AreEqual(request.Nom, profile.Agence!.Nom);
        Assert.AreEqual(request.Email, profile.Agence.Mail);
    }

    [TestMethod]
    public async Task ProRequestsRepositoryShouldListFilterDecideAndPreventDoubleProcessing()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new DemandesProRepository(db);

        var pending = await repo.ListAsync(new RechercheDemandesPro(null, StatutDemandePro.EnAttente, 1, 10));
        Assert.AreEqual(2, pending.Total);
        Assert.AreEqual(2, pending.Compteurs.EnAttente);
        Assert.AreEqual(0, pending.Compteurs.Acceptees);

        var filtered = await repo.ListAsync(new RechercheDemandesPro("Jardins", StatutDemandePro.EnAttente, 1, 10));
        Assert.AreEqual(1, filtered.Total);
        Assert.AreEqual(TypeDemandePro.CreationAgence, filtered.Elements[0].Type);

        var agencyRef = new ReferenceDemandePro(TypeDemandePro.CreationAgence, "10");
        var detail = await repo.GetDetailAsync(agencyRef);
        Assert.IsNotNull(detail);
        Assert.AreEqual(1, detail.Justificatifs.Count);

        var doc = await repo.GetJustificatifAsync(agencyRef, detail.Justificatifs[0].Id);
        Assert.IsNotNull(doc);
        Assert.AreEqual("bce.txt", doc.NomFichier);

        // Accepter la demande d'agence enregistre la décision ; un second traitement renvoie DejaTraitee.
        var acceptAgency = await repo.DeciderAsync(agencyRef, 1, new DecisionDemandePro(StatutDemandePro.Acceptee, null, NowUtc));
        Assert.AreEqual(ResultatDecisionDemandePro.Enregistree, acceptAgency.Resultat);
        Assert.AreEqual("client@example.test", acceptAgency.EmailDemandeur);

        var duplicate = await repo.DeciderAsync(agencyRef, 1, new DecisionDemandePro(StatutDemandePro.Refusee, "Doublon", NowUtc.AddMinutes(5)));
        Assert.AreEqual(ResultatDecisionDemandePro.DejaTraitee, duplicate.Resultat);
        Assert.AreEqual(StatutDemandePro.Acceptee, duplicate.Decision?.Statut);

        // Accepter une demande notaire passe IsVerified à true et clôt VerificationRequestId.
        var notaryItem = pending.Elements.Single(e => e.Type == TypeDemandePro.VerificationNotaire);
        var notaryRef = new ReferenceDemandePro(TypeDemandePro.VerificationNotaire, notaryItem.Reference);
        var acceptNotary = await repo.DeciderAsync(notaryRef, 1, new DecisionDemandePro(StatutDemandePro.Acceptee, null, NowUtc));
        Assert.AreEqual(ResultatDecisionDemandePro.Enregistree, acceptNotary.Resultat);

        var notaryEntity = await db.Notaries.AsNoTracking().SingleAsync(n => n.UserId == 3);
        Assert.IsTrue(notaryEntity.IsVerified);
        Assert.IsNull(notaryEntity.VerificationRequestId);

        Assert.AreEqual(0, await repo.CountEnAttenteAsync());
        var accepted = await repo.ListAsync(new RechercheDemandesPro(null, StatutDemandePro.Acceptee, 1, 10));
        Assert.AreEqual(2, accepted.Total);
    }

    [TestMethod]
    public async Task GetDetailShouldSupportAgencyContactColumnsAndProcessedStatus()
    {
        await using var db = await CreateSeededContextAsync();
        db.DemandesCreationAgence.Add(new DemandeCreationAgenceEntity
        {
            Id = 11,
            Nom = "Agence Contact UC28",
            Rue = "Rue de la Loi",
            Numero = "16",
            CodePostal = "1000",
            Localite = "Bruxelles",
            Email = "pro@agence-uc28.test",
            Telephone = "+32 2 111 22 33",
            NumeroBce = "0811222333",
            UtilisateurId = 2,
            DateDemandeUtc = NowUtc.UtcDateTime,
            ConditionsAccepteesUtc = NowUtc.UtcDateTime,
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var repo = new DemandesProRepository(db);

        // Demande UC28 avec colonnes d'adresse/contact renseignées (N1).
        var uc28Detail = await repo.GetDetailAsync(new ReferenceDemandePro(TypeDemandePro.CreationAgence, "11"));
        Assert.IsNotNull(uc28Detail);
        Assert.AreEqual("pro@agence-uc28.test", uc28Detail.DemandeurEmail);
        Assert.AreEqual("+32 2 111 22 33", uc28Detail.DemandeurTelephone);
        Assert.AreEqual("Rue de la Loi 16 · pro@agence-uc28.test · +32 2 111 22 33", uc28Detail.Description);
        Assert.AreEqual(StatutDemandePro.EnAttente, uc28Detail.Resume.Statut);

        // Demande historique sans rue (seeder UC39) puis marquée déjà traitée : retourne le statut et la décision.
        var legacyRef = new ReferenceDemandePro(TypeDemandePro.CreationAgence, "10");
        await repo.DeciderAsync(legacyRef, 1, new DecisionDemandePro(StatutDemandePro.Acceptee, null, NowUtc));
        var processedDetail = await repo.GetDetailAsync(legacyRef);
        Assert.IsNotNull(processedDetail);
        Assert.AreEqual(StatutDemandePro.Acceptee, processedDetail.Resume.Statut);
        Assert.IsNotNull(processedDetail.Decision);
        Assert.AreEqual("Nouvelle agence", processedDetail.Description);
    }

    [TestMethod]
    public async Task FaqAdminRepositoryShouldSearchCrudAndManageFourLanguages()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new FaqAdminRepository(db);

        var created = await repo.CreerAsync(1, new SaisieQuestionFaq(
            "recherche",
            new Dictionary<string, TexteFaq>
            {
                ["fr"] = new("Comment filtrer ?", "Utilisez les filtres de province."),
                ["en"] = new("How to filter?", "Use the province filters."),
            }));
        Assert.AreEqual("recherche", created.CodeCategorie);
        CollectionAssert.AreEquivalent(new[] { "fr", "en" }, created.Textes.Keys.ToArray());

        // La recherche porte aussi sur les réponses et sur les traductions.
        var byAnswer = await repo.ListAsync(new RechercheFaqAdmin("province", "recherche", 1, 10));
        Assert.AreEqual(1, byAnswer.Total);

        var updated = await repo.ModifierAsync(created.Id, new SaisieQuestionFaq(
            null,
            new Dictionary<string, TexteFaq>
            {
                ["fr"] = new("Comment filtrer un bien ?", "Utilisez la barre de recherche."),
                ["nl"] = new("Hoe filteren?", "Gebruik de zoekbalk."),
            }));
        Assert.IsNotNull(updated);
        Assert.IsNull(updated.CodeCategorie);
        CollectionAssert.AreEquivalent(new[] { "fr", "nl" }, updated.Textes.Keys.ToArray());

        Assert.IsTrue(await repo.SupprimerAsync(created.Id));
        Assert.IsFalse(await repo.SupprimerAsync(created.Id));
    }

    [TestMethod]
    public async Task ConditionsRepositoryShouldKeepDraftPrivatePublishAndFallbackToFrench()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new ConditionsUtilisationRepository(db);

        // Sans version publiée, un brouillon n'est jamais exposé au public.
        await repo.EnregistrerBrouillonAsync(
            1,
            new Dictionary<string, string> { ["fr"] = "Version brouillon", ["en"] = "Draft version" },
            NowUtc);
        Assert.IsNull(await repo.GetPublieesAsync("fr"));

        var (resultat, version) = await repo.PublierBrouillonAsync(1, NowUtc.AddMinutes(10));
        Assert.AreEqual(ResultatPublicationConditions.Publiee, resultat);
        Assert.IsNotNull(version?.DatePublicationUtc);

        var publicEn = await repo.GetPublieesAsync("en");
        Assert.AreEqual("en", publicEn?.Langue);
        Assert.AreEqual("Draft version", publicEn?.Contenu);

        // Repli sur le français si la langue demandée n'est pas traduite.
        var publicDe = await repo.GetPublieesAsync("de");
        Assert.AreEqual("fr", publicDe?.Langue);
        Assert.AreEqual("Version brouillon", publicDe?.Contenu);

        // Publier sans nouveau brouillon renvoie AucunBrouillon.
        var (secondResult, _) = await repo.PublierBrouillonAsync(1, NowUtc.AddMinutes(20));
        Assert.AreEqual(ResultatPublicationConditions.AucunBrouillon, secondResult);
    }

    [TestMethod]
    public async Task DashboardRepositoryShouldCountPendingItemsAndSortRecentReportsWithPriority()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new TableauDeBordAdminRepository(db);

        var counters = await repo.GetCompteursModerationAsync();
        Assert.AreEqual(1, counters.UtilisateursSignales);
        Assert.AreEqual(1, counters.AnnoncesSignalees);
        Assert.AreEqual(1, counters.AvisSignales);

        var recent = await repo.ListSignalementsRecentsAsync(3);
        Assert.AreEqual(3, recent.Count);
        Assert.AreEqual(TypeSignalementRecent.Annonce, recent[0].Type);
        Assert.AreEqual(PrioriteModeration.Haute, recent[0].Priorite);
        Assert.AreEqual(2, recent[0].NombreSignalements);
        Assert.AreEqual(PrioriteModeration.Normale, recent[1].Priorite);
    }

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"contenus-admin-{Guid.NewGuid()}")
            .Options;
        var db = new ApplicationDbContext(options);

        var notaryRole = new IdentityRole { Id = "role-notaire", Name = RoleNames.Notaire, NormalizedName = RoleNames.Notaire.ToUpperInvariant() };
        var adminIdentity = new ApplicationUser { Id = "id-admin", UserName = "admin@example.test", Email = "admin@example.test", EmailConfirmed = true };
        var clientIdentity = new ApplicationUser { Id = "id-client", UserName = "client@example.test", Email = "client@example.test", EmailConfirmed = true };
        var notaryIdentity = new ApplicationUser { Id = "id-notaire", UserName = "notaire@example.test", Email = "notaire@example.test", EmailConfirmed = true };
        db.Roles.Add(notaryRole);
        db.Users.AddRange(adminIdentity, clientIdentity, notaryIdentity);
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = notaryIdentity.Id, RoleId = notaryRole.Id });

        var admin = new UtilisateurEntity { Id = 1, IdentityUserId = adminIdentity.Id, IdentityUser = adminIdentity, Prenom = "Admin", Nom = "Test", DateInscription = NowUtc.UtcDateTime };
        var client = new UtilisateurEntity { Id = 2, IdentityUserId = clientIdentity.Id, IdentityUser = clientIdentity, Prenom = "Antoine", Nom = "Laurent", DateInscription = NowUtc.UtcDateTime };
        var notaryUser = new UtilisateurEntity { Id = 3, IdentityUserId = notaryIdentity.Id, IdentityUser = notaryIdentity, Prenom = "Élodie", Nom = "Dupont", DateInscription = NowUtc.UtcDateTime };
        db.Utilisateurs.AddRange(admin, client, notaryUser);

        var notaryGuid = Guid.NewGuid();
        db.Notaries.Add(new NotaryEntity
        {
            UserId = notaryUser.Id,
            User = notaryUser,
            City = "Namur",
            PostalCode = "5000",
            IsVerified = false,
            VerificationRequestId = notaryGuid,
        });

        db.DemandesCreationAgence.Add(new DemandeCreationAgenceEntity
        {
            Id = 10,
            Nom = "Agence Les Jardins",
            Description = "Nouvelle agence",
            Localite = "Liège",
            CodePostal = "4000",
            NumeroBce = "0712.345.678",
            UtilisateurId = client.Id,
            DateDemandeUtc = NowUtc.AddHours(-2).UtcDateTime,
        });

        db.JustificatifsDemandesPro.Add(new JustificatifDemandeProEntity
        {
            TypeDemande = ReglesDemandesPro.CodeTypeCreationAgence,
            Reference = "10",
            NomFichier = "bce.txt",
            TypeContenu = "text/plain",
            Taille = 4,
            Contenu = Encoding.UTF8.GetBytes("test"),
            DateDepotUtc = NowUtc.UtcDateTime,
        });

        db.CategoriesFaq.Add(new CategorieFaqEntity { Id = 1, Code = "recherche", Ordre = 1 });

        // Données de signalement pour le tableau de bord : 2 signalements sur le bien (priorité haute), 1 sur avis, 1 sur utilisateur.
        var bien = new BienEntity { Id = 100, Titre = "Maison test", AnnonceurId = client.Id, StatutPublication = StatutAnnonce.Publiee };
        var bienRetire = new BienEntity { Id = 101, Titre = "Retirée", AnnonceurId = client.Id, StatutPublication = StatutAnnonce.RetireeParModeration };
        db.Biens.AddRange(bien, bienRetire);
        db.SignalementsBiens.AddRange(
            new SignalementBienEntity { BienId = 100, AuteurId = admin.Id, Motif = "MISLEADING_CONTENT", Commentaire = "Photos fausses", DateSignalement = NowUtc.UtcDateTime, Statut = ReglesModerationAdmin.StatutSignalementEnAttente },
            new SignalementBienEntity { BienId = 100, AuteurId = notaryUser.Id, Motif = "SPAM", DateSignalement = NowUtc.AddMinutes(-10).UtcDateTime, Statut = ReglesModerationAdmin.StatutSignalementEnAttente },
            new SignalementBienEntity { BienId = 101, AuteurId = admin.Id, Motif = "SPAM", DateSignalement = NowUtc.UtcDateTime, Statut = ReglesModerationAdmin.StatutSignalementEnAttente });

        var avis = new AvisEntity { Id = 200, NbEtoiles = 1, Libelle = "Mauvais", AuteurId = client.Id, UtilisateurEvalueId = notaryUser.Id, DatePublication = NowUtc.UtcDateTime };
        db.Avis.Add(avis);
        db.SignalementsAvis.Add(new SignalementAvisEntity
        {
            AvisId = 200,
            AuteurId = admin.Id,
            Motif = ReferentielSignalementAvis.MotifProposInappropries,
            DateSignalement = NowUtc.AddMinutes(-5).UtcDateTime,
            Statut = ReferentielSignalementAvis.StatutEnAttente,
        });

        db.SignalementsUtilisateurs.Add(new SignalementUtilisateurEntity
        {
            UtilisateurSignaleId = client.Id,
            AuteurId = admin.Id,
            Motif = "SUSPICIOUS_BEHAVIOR",
            DateSignalement = NowUtc.AddMinutes(-30).UtcDateTime,
            Statut = ReglesModerationAdmin.StatutSignalementEnAttente,
        });

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return db;
    }
}
