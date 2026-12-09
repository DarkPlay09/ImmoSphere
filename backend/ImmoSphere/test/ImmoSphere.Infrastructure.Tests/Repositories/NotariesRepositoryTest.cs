using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Exceptions.Notaries;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Persistence.Seeders;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class NotariesRepositoryTest
{
    [TestMethod]
    public async Task GetAllReturnsOnlyVerifiedUsersWithNotaryRole()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", true, "notary-role", "claire@example.test");
        AddProfile(context, 2, "Lambert", false, "notary-role", "julien@example.test");
        AddProfile(context, 3, "Martin", true, "client-role", "alex@example.test");
        AddProfile(context, 4, "Robert", true, "notary-role", null);
        AddProfile(context, 5, "Adam", true, "notary-role", "alice@example.test");
        AddProfile(context, 6, "Bernard", true, "notary-role", "");
        AddProfile(context, 7, "Leroy", true, "notary-role", "   ");
        AddProfile(context, 8, "Simon", true, null, "simon@example.test");
        AddProfile(context, 9, "Petit", true, "notary-role", "petit@example.test", hasNotaryProfile: false);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("user-5", result[0].Id);
        Assert.AreEqual("user-1", result[1].Id);
        Assert.AreEqual("Claire Dubois", result[1].FullName);
        Assert.IsTrue(result[1].IsVerified);
        Assert.AreEqual("Liège", result[1].Province);
        Assert.AreEqual("claire@example.test", result[1].Email);
        Assert.AreEqual("Rue de la Station", result[1].Street);
        Assert.AreEqual("12A", result[1].Number);
        Assert.AreEqual("3", result[1].Box);
        Assert.AreEqual("4000", result[1].PostalCode);
        Assert.AreEqual("Liège", result[1].City);
        Assert.AreEqual("Étude notariale de démonstration.", result[1].Description);
        CollectionAssert.AreEqual(new[] { "FR", "NL" }, result[1].Languages.ToArray());
    }

    [TestMethod]
    public async Task BceValidatedNotaryAppearsAsVerifiedAfterEmailConfirmation()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", false, "notary-role", "claire@example.test");
        context.Utilisateurs.Local.Single().NotaryBceNumber = "0999999999";
        await context.SaveChangesAsync();
        var repository = new NotariesRepository(context);
        Assert.AreEqual(0, (await repository.GetAllNotariesAsync()).Count);

        context.Users.Local.Single().EmailConfirmed = true;
        context.Notaries.Local.Single().IsVerified = true;
        await context.SaveChangesAsync();
        var result = (await repository.GetAllNotariesAsync()).Single();
        Assert.IsTrue(result.IsVerified);
        Assert.IsTrue(result.IsBceValidated);
        Assert.IsFalse(result.IsIdentityVerified);
    }

    [TestMethod]
    public async Task VerifiedNotaryWithoutProvinceIsNotListedUntilProfileIsCompleted()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", true, "notary-role", "claire@example.test");
        context.Notaries.Local.Single().ProvinceId = null;
        await context.SaveChangesAsync();
        var repository = new NotariesRepository(context);
        Assert.AreEqual(0, (await repository.GetAllNotariesAsync()).Count);
        context.Notaries.Local.Single().ProvinceId = 1;
        await context.SaveChangesAsync();
        Assert.AreEqual(1, (await repository.GetAllNotariesAsync()).Count);
    }

    [TestMethod]
    [DataRow(false, "notary-role", "valid@example.test", true)]
    [DataRow(true, "client-role", "valid@example.test", true)]
    [DataRow(true, null, "valid@example.test", true)]
    [DataRow(true, "notary-role", null, true)]
    [DataRow(true, "notary-role", "", true)]
    [DataRow(true, "notary-role", " \t\r\n", true)]
    [DataRow(true, "notary-role", "valid@example.test", false)]
    public async Task GetAllExcludesIneligibleNotary(bool verified, string? roleId,
        string? email, bool hasNotaryProfile)
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", verified, roleId, email, hasNotaryProfile);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task GetAllReturnsAnEmptyListWhenNoNotaryExists()
    {
        await using var context = CreateContext();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task GetAllSortsByLastNameThenFirstNameThenId()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 4, "Dubois", true, "notary-role", "4@example.test", firstName: "Zoé");
        AddProfile(context, 3, "Dubois", true, "notary-role", "3@example.test", firstName: "Anne");
        AddProfile(context, 2, "Dubois", true, "notary-role", "2@example.test", firstName: "Anne");
        AddProfile(context, 1, "Adam", true, "notary-role", "1@example.test", firstName: "Zoé");
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        CollectionAssert.AreEqual(new[] { "user-1", "user-2", "user-3", "user-4" },
            result.Select(n => n.Id).ToArray());
    }

    [TestMethod]
    public async Task GetAllReturnsEmptyLanguagesWhenNoneAreRecorded()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", true, "notary-role", "claire@example.test", hasLanguages: false);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(0, result[0].Languages.Count);
    }

    [TestMethod]
    public async Task GetAllPreservesMissingAddressAndDescriptionForExistingNotary()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", true, "notary-role", "claire@example.test", hasAddress: false);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        Assert.AreEqual(1, result.Count);
        Assert.IsNull(result[0].Street);
        Assert.IsNull(result[0].Number);
        Assert.IsNull(result[0].Box);
        Assert.IsNull(result[0].PostalCode);
        Assert.IsNull(result[0].City);
        Assert.IsNull(result[0].Description);
    }

    [TestMethod]
    public async Task GetAllPreservesAddressWithoutBox()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", true, "notary-role", "claire@example.test", box: null);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual("12A", result[0].Number);
        Assert.IsNull(result[0].Box);
        Assert.AreEqual("Liège", result[0].City);
    }

    [TestMethod]
    public async Task GetAllDoesNotDuplicateNotaryWithMultipleRoles()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", true, "notary-role", "claire@example.test");
        context.UserRoles.Add(new IdentityUserRole<string> { UserId = "user-1", RoleId = "client-role" });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual("user-1", result[0].Id);
    }

    [TestMethod]
    public async Task GetAllPropagatesContextFailure()
    {
        var context = CreateContext();
        var repository = new NotariesRepository(context);
        await context.DisposeAsync();

        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => repository.GetAllNotariesAsync());
    }

    [TestMethod]
    [DataRow("Dub", null, null, "user-1,user-2")]
    [DataRow("claire", null, null, "user-1")]
    [DataRow("DUBOIS Claire", null, null, "user-1")]
    [DataRow("  Claire   Dubois  ", null, null, "user-1")]
    [DataRow("Elodie", null, null, "user-3")]
    [DataRow(null, "LIEGE", null, "user-1")]
    [DataRow(null, "bres", null, "user-2")]
    [DataRow(null, null, "liege", "user-1,user-2")]
    [DataRow(null, null, "NAM", "user-4,user-3")]
    [DataRow("Dubois", "Liège", null, "user-1")]
    [DataRow("Dubois", null, "Liège", "user-1,user-2")]
    [DataRow(null, "Bressoux", "Liège", "user-2")]
    [DataRow("Dubois", "Bressoux", "Liège", "user-2")]
    [DataRow("Dubois", "Liège", "Namur", "")]
    [DataRow("Inconnu", null, null, "")]
    [DataRow(null, "Inconnue", null, "")]
    [DataRow(null, null, "Inconnue", "")]
    [DataRow("Dubois Inconnu", null, null, "")]
    [DataRow("%", null, null, "")]
    [DataRow("_", null, null, "")]
    [DataRow(null, null, null, "user-4,user-1,user-2,user-3")]
    [DataRow("  ", "", "  ", "user-4,user-1,user-2,user-3")]
    public async Task SearchAppliesFiltersAndKeepsOnlyEligibleNotaries(string? name, string? city,
        string? province, string expectedIds)
    {
        await using var context = CreateContext();
        await AddSearchData(context);

        var result = await new NotariesRepository(context).SearchNotariesAsync(name, city, province);

        CollectionAssert.AreEqual(expectedIds.Split(',', StringSplitOptions.RemoveEmptyEntries),
            result.Select(n => n.Id).ToArray());
    }

    [TestMethod]
    public async Task SearchKeepsTheCompleteNotaryAddressAndDescription()
    {
        await using var context = CreateContext();
        await AddSearchData(context);
        var result = await new NotariesRepository(context).SearchNotariesAsync("Claire", "Liège", "Liège");
        Assert.AreEqual(1, result.Count);
        var notary = result[0];
        Assert.AreEqual("user-1", notary.Id);
        Assert.AreEqual("Claire Dubois", notary.FullName);
        Assert.AreEqual("Liège", notary.Province);
        Assert.AreEqual("claire@example.test", notary.Email);
        CollectionAssert.AreEqual(new[] { "FR", "NL" }, notary.Languages.ToArray());
        Assert.AreEqual("Rue de la Station", notary.Street);
        Assert.AreEqual("12A", notary.Number);
        Assert.AreEqual("3", notary.Box);
        Assert.AreEqual("4000", notary.PostalCode);
        Assert.AreEqual("Liège", notary.City);
        Assert.AreEqual("Étude notariale de démonstration.", notary.Description);
    }

    [TestMethod]
    public async Task SearchReturnsEmptyListOnEmptyDatabase()
    {
        await using var context = CreateContext();
        var result = await new NotariesRepository(context).SearchNotariesAsync("Dubois", null, null);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task SearchPropagatesContextFailure()
    {
        var context = CreateContext();
        var repository = new NotariesRepository(context);
        await context.DisposeAsync();
        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() =>
            repository.SearchNotariesAsync(null, "Liège", null));
    }

    [TestMethod]
    public async Task GetByIdReturnsTheRequestedNotaryWithItsProfile()
    {
        await using var context = CreateContext();
        await AddSearchData(context);

        var notary = await new NotariesRepository(context).GetNotaryByIdAsync("user-1");

        Assert.IsNotNull(notary);
        Assert.AreEqual("user-1", notary.Id);
        Assert.AreEqual("Claire Dubois", notary.FullName);
        Assert.AreEqual("Liège", notary.Province);
        Assert.AreEqual("claire@example.test", notary.Email);
        Assert.AreEqual("Rue de la Station", notary.Street);
        Assert.AreEqual("12A", notary.Number);
        Assert.AreEqual("3", notary.Box);
        Assert.AreEqual("4000", notary.PostalCode);
        Assert.AreEqual("Liège", notary.City);
        Assert.AreEqual("Étude notariale de démonstration.", notary.Description);
        Assert.IsTrue(notary.IsVerified);
        CollectionAssert.AreEqual(new[] { "FR", "NL" }, notary.Languages.ToArray());
    }

    [TestMethod]
    public async Task GetByIdReturnsOnlyRatedReviewsReceivedByTheNotaryInPublicationOrder()
    {
        await using var context = CreateContext();
        await AddSearchData(context);
        var date = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        context.Avis.AddRange(
            new AvisEntity { Id = 1, AuteurId = 4, UtilisateurEvalueId = 1, NbEtoiles = 4, Libelle = "Bon suivi", DatePublication = date },
            new AvisEntity { Id = 2, AuteurId = 3, UtilisateurEvalueId = 1, NbEtoiles = 5, Libelle = "Très bien", DatePublication = date.AddDays(1) },
            new AvisEntity { Id = 3, AuteurId = 4, UtilisateurEvalueId = 2, NbEtoiles = 5, DatePublication = date },
            new AvisEntity { Id = 4, AuteurId = 1, UtilisateurEvalueId = 2, NbEtoiles = 2, DatePublication = date },
            new AvisEntity { Id = 5, AuteurId = 3, UtilisateurEvalueId = 1, NbEtoiles = null, DatePublication = date },
            new AvisEntity { Id = 6, AuteurId = 3, UtilisateurEvalueId = 1, NbEtoiles = 6, DatePublication = date },
            new AvisEntity { Id = 7, AuteurId = null, UtilisateurEvalueId = 1, NbEtoiles = 3, DatePublication = date.AddDays(1) });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var repository = new NotariesRepository(context);
        var notary = await repository.GetNotaryByIdAsync("user-1");

        Assert.IsNotNull(notary);
        CollectionAssert.AreEqual(new[] { 7, 2, 1 }, notary.Reviews.Select(a => a.Id).ToArray());
        Assert.AreEqual(string.Empty, notary.Reviews[0].NomAuteur);
        Assert.AreEqual("Élodie M.", notary.Reviews[1].NomAuteur);
        Assert.AreEqual("Très bien", notary.Reviews[1].Commentaire);
        Assert.AreEqual(5, notary.Reviews[1].Note);
        Assert.AreEqual(date.AddDays(1), notary.Reviews[1].DatePublication);
        Assert.AreEqual(0, (await repository.GetAllNotariesAsync()).Single(n => n.Id == "user-1").Reviews.Count);
        Assert.AreEqual(0, (await repository.SearchNotariesAsync("Claire", null, null)).Single(n => n.Id == "user-1").Reviews.Count);
    }

    [TestMethod]
    [DataRow("unknown")]
    [DataRow("1")]
    [DataRow("user-5")]
    [DataRow("user-6")]
    [DataRow("user-7")]
    [DataRow("user-8")]
    [DataRow("user-9")]
    [DataRow("user-10")]
    [DataRow("user-11")]
    public async Task GetByIdReturnsNullForUnknownOrIneligibleNotary(string id)
    {
        await using var context = CreateContext();
        await AddSearchData(context);

        var notary = await new NotariesRepository(context).GetNotaryByIdAsync(id);

        Assert.IsNull(notary);
    }

    [TestMethod]
    public async Task GetByIdReturnsNullForNotaryWithoutProvince()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", true, "notary-role", "claire@example.test");
        context.Notaries.Local.Single().ProvinceId = null;
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var notary = await new NotariesRepository(context).GetNotaryByIdAsync("user-1");

        Assert.IsNull(notary);
    }

    [TestMethod]
    public async Task GetByIdPropagatesContextFailure()
    {
        var context = CreateContext();
        var repository = new NotariesRepository(context);
        await context.DisposeAsync();

        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() =>
            repository.GetNotaryByIdAsync("user-1"));
    }

    private static async Task AddSearchData(ApplicationDbContext context)
    {
        AddReferenceData(context);
        context.Provinces.Add(new ProvinceEntity { Id = 2, Libelle = "Namur" });
        AddProfile(context, 1, "Dubois", true, "notary-role", "claire@example.test");
        AddProfile(context, 2, "Dubois", true, "notary-role", "julien@example.test", firstName: "Julien");
        AddProfile(context, 3, "Martin", true, "notary-role", "elodie@example.test", firstName: "Élodie");
        AddProfile(context, 4, "Adam", true, "notary-role", "alice@example.test", firstName: "Alice");
        // Tous les profils suivants correspondent aux filtres Dubois/Liège mais doivent être exclus.
        AddProfile(context, 5, "Dubois", false, "notary-role", "5@example.test");
        AddProfile(context, 6, "Dubois", true, "client-role", "6@example.test");
        AddProfile(context, 7, "Dubois", true, null, "7@example.test");
        AddProfile(context, 8, "Dubois", true, "notary-role", null);
        AddProfile(context, 9, "Dubois", true, "notary-role", "   ");
        AddProfile(context, 10, "Dubois", true, "notary-role", "10@example.test", hasNotaryProfile: false);
        AddProfile(context, 11, "Dubois", true, "notary-role", "");
        context.UserRoles.Add(new IdentityUserRole<string> { UserId = "user-1", RoleId = "client-role" });
        context.Notaries.Local.Single(n => n.UserId == 2).City = "Bressoux";
        var elodie = context.Notaries.Local.Single(n => n.UserId == 3);
        elodie.City = "Namur";
        elodie.ProvinceId = 2;
        var alice = context.Notaries.Local.Single(n => n.UserId == 4);
        alice.City = null;
        alice.ProvinceId = 2;
        // Adam n'a pas de localité, mais doit ressortir lors d'une recherche par province.
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
    }

    [TestMethod]
    public async Task AssociationRequestIsStoredAndIdenticalRetryReturnsSameReceipt()
    {
        await using var context = await CreateAssociationContext();
        var repository = new NotaryAssociationRepository(context);

        var receipt = await repository.CreateAsync("user-1", "user-2", 18, "Bonjour");
        var retry = await repository.CreateAsync("user-1", "user-2", 18, "Bonjour");

        Assert.AreEqual(receipt, retry);
        Assert.AreEqual("pending", receipt.Status);
        Assert.AreEqual("18", receipt.FileId);
        Assert.AreEqual("user-2", receipt.NotaryId);
        Assert.AreEqual("Claire Dubois", receipt.NotaryName);
        Assert.AreEqual("Maison", receipt.FileTitle);
        Assert.AreEqual("4000 Liège", receipt.FileLocation);
        var saved = await context.NotaryAssociations.SingleAsync();
        Assert.AreEqual(1, saved.UtilisateurId);
        Assert.AreEqual(2, saved.NotaryId);
        Assert.AreEqual(18, saved.BienId);
        Assert.AreEqual("Bonjour", saved.Message);
        Assert.AreEqual(NotaryAssociationStatuses.Pending, saved.StatusId);
        Assert.AreEqual(0, await context.Ventes.CountAsync());
    }

    [TestMethod]
    public async Task AssociationRequestRejectsAnotherPendingRequestForSameProperty()
    {
        await using var context = await CreateAssociationContext();
        var repository = new NotaryAssociationRepository(context);
        await repository.CreateAsync("user-1", "user-2", 18, null);

        await Assert.ThrowsExactlyAsync<NotaryAssociationConflictException>(() =>
            repository.CreateAsync("user-1", "user-3", 18, null));
        await Assert.ThrowsExactlyAsync<NotaryAssociationConflictException>(() =>
            repository.CreateAsync("user-1", "user-2", 18, "Message différent"));
        Assert.AreEqual(1, await context.NotaryAssociations.CountAsync());
    }

    [TestMethod]
    public async Task AssociationRequestRejectsPropertyOnlyFavoritedByAnotherUser()
    {
        await using var context = await CreateAssociationContext();
        var repository = new NotaryAssociationRepository(context);

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() =>
            repository.CreateAsync("user-3", "user-2", 18, null));
        Assert.AreEqual(0, await context.NotaryAssociations.CountAsync());
    }

    [TestMethod]
    public async Task AssociationRequestRejectsUnverifiedNotaryAndUnpublishedProperty()
    {
        await using var context = await CreateAssociationContext();
        var repository = new NotaryAssociationRepository(context);
        var notary = await context.Notaries.SingleAsync(n => n.UserId == 2);
        notary.IsVerified = false;
        await context.SaveChangesAsync();
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() =>
            repository.CreateAsync("user-1", "user-2", 18, null));

        var bien = await context.Biens.SingleAsync();
        bien.StatutPublication = StatutAnnonce.Brouillon;
        await context.SaveChangesAsync();
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() =>
            repository.CreateAsync("user-1", "user-3", 18, null));
        Assert.AreEqual(0, await context.NotaryAssociations.CountAsync());
    }

    [TestMethod]
    public async Task AssociationRequestRejectsUnknownUserOrMissingProperty()
    {
        await using var context = await CreateAssociationContext();
        var repository = new NotaryAssociationRepository(context);
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() =>
            repository.CreateAsync("unknown", "user-2", 18, null));
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() =>
            repository.CreateAsync("user-1", "user-2", 999, null));
        Assert.AreEqual(0, await context.NotaryAssociations.CountAsync());
    }

    [TestMethod]
    public async Task AssociationRequestRejectsAlreadyAcceptedAssociation()
    {
        await using var context = await CreateAssociationContext();
        var repository = new NotaryAssociationRepository(context);
        await repository.CreateAsync("user-1", "user-2", 18, null);
        var association = await context.NotaryAssociations.SingleAsync();
        association.StatusId = NotaryAssociationStatuses.Accepted;
        await context.SaveChangesAsync();

        await Assert.ThrowsExactlyAsync<NotaryAssociationConflictException>(() =>
            repository.CreateAsync("user-1", "user-3", 18, null));
        Assert.AreEqual(1, await context.NotaryAssociations.CountAsync());
    }

    [TestMethod]
    public async Task AssociationRequestCanBeCreatedAfterRefusalOrExpiration()
    {
        await using var context = await CreateAssociationContext();
        var repository = new NotaryAssociationRepository(context);
        await repository.CreateAsync("user-1", "user-2", 18, null);
        var association = await context.NotaryAssociations.SingleAsync();
        association.StatusId = NotaryAssociationStatuses.Refused;
        await context.SaveChangesAsync();

        await repository.CreateAsync("user-1", "user-3", 18, null);
        var pending = await context.NotaryAssociations.SingleAsync(a =>
            a.StatusId == NotaryAssociationStatuses.Pending);
        pending.StatusId = NotaryAssociationStatuses.Expired;
        await context.SaveChangesAsync();

        await repository.CreateAsync("user-1", "user-2", 18, null);
        Assert.AreEqual(3, await context.NotaryAssociations.CountAsync());
        Assert.AreEqual(1, await context.NotaryAssociations.CountAsync(a =>
            a.StatusId == NotaryAssociationStatuses.Pending));
    }

    [TestMethod]
    public async Task AssociationStatusSeederIsIdempotent()
    {
        await using var context = CreateContext();
        await DatabaseSeeder.SeedNotaryAssociationStatusesAsync(context);
        await DatabaseSeeder.SeedNotaryAssociationStatusesAsync(context);

        var statuses = await context.NotaryAssociationStatuses.OrderBy(s => s.Id).ToListAsync();
        CollectionAssert.AreEqual(new[] { "Demandé", "Accepté", "Refusé", "Expiré" },
            statuses.Select(s => s.Libelle).ToArray());
    }

    [TestMethod]
    public async Task ReceivedRequestsOnlyReturnsOwnRequestsInReverseChronologicalOrder()
    {
        await using var context = await CreateAssociationContext();
        var bien = await context.Biens.SingleAsync();
        bien.Prix = 285000m;
        bien.Rue = "Quai de la Meuse";
        context.PebBiens.Add(new PebBienEntity { Id = 1, Libelle = "B" });
        bien.PebBienId = 1;
        context.Images.AddRange(
            new ImageEntity { Id = 1, BienId = 18, Ordre = 2, Chemin = "second.jpg" },
            new ImageEntity { Id = 2, BienId = 18, Ordre = 1, Chemin = "first.jpg" });
        var client = await context.Utilisateurs.SingleAsync(u => u.Id == 1);
        client.PhotoProfil = "avatar.jpg";
        var now = new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);
        var pending = AddAssociationRequest(context, 2, NotaryAssociationStatuses.Pending, now);
        AddProfile(context, 4, "Autre", false, "client-role", "another@example.test", hasNotaryProfile: false);
        var accepted = AddAssociationRequest(context, 2, NotaryAssociationStatuses.Accepted, now.AddDays(-1));
        accepted.UtilisateurId = 4;
        var expired = AddAssociationRequest(context, 2, NotaryAssociationStatuses.Expired, now.AddDays(-3));
        var refused = AddAssociationRequest(context, 2, NotaryAssociationStatuses.Refused, now.AddDays(-2));
        var other = AddAssociationRequest(context, 3, NotaryAssociationStatuses.Refused, now.AddHours(1));
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var repository = new NotaryAssociationRepository(context);
        var result = await repository.GetReceivedRequestsAsync("user-2");

        CollectionAssert.AreEqual(new[] { pending.Id, accepted.Id, refused.Id, expired.Id }, result.Select(r => r.Id).ToArray());
        Assert.AreEqual("pending", result[0].Status);
        Assert.AreEqual("accepted", result[1].Status);
        Assert.AreEqual("refused", result[2].Status);
        Assert.AreEqual("expired", result[3].Status);
        Assert.AreEqual(now, result[0].ReceivedAt);
        Assert.AreEqual(pending.Id.ToString(), result[0].Reference);
        Assert.AreEqual("purchase", result[0].TransactionType);
        Assert.AreEqual("user-1", result[0].Client.Id);
        Assert.AreEqual("Claire", result[0].Client.FirstName);
        Assert.AreEqual("Martin", result[0].Client.LastName);
        Assert.AreEqual("avatar.jpg", result[0].Client.AvatarUrl);
        Assert.AreEqual("18", result[0].Property.Id);
        Assert.AreEqual("18", result[0].Property.Reference);
        Assert.AreEqual("Maison", result[0].Property.Title);
        Assert.AreEqual("Liège", result[0].Property.City);
        Assert.AreEqual("4000", result[0].Property.PostalCode);
        Assert.AreEqual("Quai de la Meuse", result[0].Property.LocationLabel);
        Assert.AreEqual("first.jpg", result[0].Property.ImageUrl);
        Assert.AreEqual("B", result[0].Property.Peb);
        Assert.AreEqual<decimal?>(285000m, result[0].Property.Price);
        Assert.AreEqual(other.Id, (await repository.GetReceivedRequestsAsync("user-3")).Single().Id);
    }

    [TestMethod]
    public async Task ReceivedRequestsReturnsEmptyListForNotaryWithoutRequests()
    {
        await using var context = await CreateAssociationContext();
        AddAssociationRequest(context, 3, NotaryAssociationStatuses.Pending, DateTime.UtcNow);
        await context.SaveChangesAsync();
        Assert.AreEqual(0, (await new NotaryAssociationRepository(context)
            .GetReceivedRequestsAsync("user-2")).Count);
    }

    [TestMethod]
    public async Task ReceivedRequestsHidesConfidentialStreetAndHandlesMissingOptionalFields()
    {
        await using var context = await CreateAssociationContext();
        var bien = await context.Biens.SingleAsync();
        bien.Rue = "Rue privée";
        bien.EstAdresseConfidentielle = true;
        bien.Titre = null;
        context.TypesTransaction.Add(new TypeTransactionEntity { Id = 2, Libelle = "Location" });
        bien.TypeTransactionId = 2;
        AddAssociationRequest(context, 2, NotaryAssociationStatuses.Pending, DateTime.UtcNow);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var result = (await new NotaryAssociationRepository(context)
            .GetReceivedRequestsAsync("user-2")).Single();
        Assert.AreEqual("rental", result.TransactionType);
        Assert.AreEqual("Bien #18", result.Property.Title);
        Assert.IsNull(result.Property.LocationLabel);
        Assert.IsNull(result.Property.Peb);
        Assert.IsNull(result.Property.ImageUrl);
        Assert.IsNull(result.Property.Price);
        Assert.IsNull(result.Client.AvatarUrl);
    }

    [TestMethod]
    [DataRow("unknown")]
    [DataRow("user-1")]
    public async Task ReceivedRequestsRejectsUnknownUserOrClient(string identityUserId)
    {
        await using var context = await CreateAssociationContext();
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() =>
            new NotaryAssociationRepository(context).GetReceivedRequestsAsync(identityUserId));
    }

    [TestMethod]
    public async Task ReceivedRequestsRejectsNotaryWhoseRoleWasRemoved()
    {
        await using var context = await CreateAssociationContext();
        context.UserRoles.Remove(await context.UserRoles.SingleAsync(r => r.UserId == "user-2"));
        await context.SaveChangesAsync();
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() =>
            new NotaryAssociationRepository(context).GetReceivedRequestsAsync("user-2"));
    }

    [TestMethod]
    public async Task ReceivedRequestsRejectsUnverifiedNotary()
    {
        await using var context = await CreateAssociationContext();
        (await context.Notaries.SingleAsync(n => n.UserId == 2)).IsVerified = false;
        await context.SaveChangesAsync();
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() =>
            new NotaryAssociationRepository(context).GetReceivedRequestsAsync("user-2"));
    }

    [TestMethod]
    public async Task DetailReturnsClientPropertyAndMessageWithoutConfidentialStreet()
    {
        await using var context = await CreateAssociationContext();
        var request = AddAssociationRequest(context, 2, NotaryAssociationStatuses.Pending, DateTime.UtcNow);
        request.Message = "Bonjour Maître";
        var client = await context.Utilisateurs.SingleAsync(u => u.Id == 1);
        client.Telephone = "+32470123456";
        var bien = await context.Biens.SingleAsync();
        bien.NbChambres = 2;
        bien.SurfaceHab = 94m;
        bien.ConsEnergie = 148m;
        bien.Rue = "Rue privée";
        bien.EstAdresseConfidentielle = true;
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var detail = await new NotaryAssociationRepository(context).GetRequestDetailAsync("user-2", request.Id);
        Assert.AreEqual(request.Id, detail.Id);
        Assert.AreEqual("client@example.test", detail.Client.Email);
        Assert.AreEqual("+32470123456", detail.Client.Phone);
        Assert.AreEqual<int?>(2, detail.Property.Bedrooms);
        Assert.AreEqual<decimal?>(94m, detail.Property.LivingArea);
        Assert.AreEqual<decimal?>(148m, detail.Property.EnergyConsumption);
        Assert.IsNull(detail.Property.LocationLabel);
        Assert.AreEqual("Bonjour Maître", detail.Message!.Content);
        Assert.AreEqual(request.SubmittedAtUtc, detail.Message.SentAt);
    }

    [TestMethod]
    [DataRow(NotaryAssociationStatuses.Accepted, "accepted")]
    [DataRow(NotaryAssociationStatuses.Refused, "refused")]
    public async Task DecisionPersistsStatusAndCannotBeChangedAgain(int statusId, string status)
    {
        await using var context = await CreateAssociationContext();
        var request = AddAssociationRequest(context, 2, NotaryAssociationStatuses.Pending, DateTime.UtcNow);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var repository = new NotaryAssociationRepository(context);
        await repository.UpdateStatusAsync("user-2", request.Id, statusId);
        context.ChangeTracker.Clear();
        Assert.AreEqual(statusId, (await context.NotaryAssociations.SingleAsync()).StatusId);
        Assert.AreEqual(status, (await repository.GetReceivedRequestsAsync("user-2")).Single().Status);
        await Assert.ThrowsExactlyAsync<NotaryAssociationAlreadyProcessedException>(() =>
            repository.UpdateStatusAsync("user-2", request.Id, NotaryAssociationStatuses.Refused));
    }

    [TestMethod]
    public async Task DetailAndDecisionRejectOtherNotaryAndUnverifiedNotary()
    {
        await using var context = await CreateAssociationContext();
        var request = AddAssociationRequest(context, 2, NotaryAssociationStatuses.Pending, DateTime.UtcNow);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var repository = new NotaryAssociationRepository(context);
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => repository.GetRequestDetailAsync("user-3", request.Id));
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => repository.UpdateStatusAsync("user-3", request.Id, NotaryAssociationStatuses.Accepted));
        (await context.Notaries.SingleAsync(n => n.UserId == 2)).IsVerified = false;
        await context.SaveChangesAsync();
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => repository.GetRequestDetailAsync("user-2", request.Id));
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => repository.UpdateStatusAsync("user-2", request.Id, NotaryAssociationStatuses.Refused));
        Assert.AreEqual(NotaryAssociationStatuses.Pending, (await context.NotaryAssociations.SingleAsync()).StatusId);
    }

    [TestMethod]
    public async Task ExpiredRequestCannotBeAcceptedOrRefused()
    {
        await using var context = await CreateAssociationContext();
        var request = AddAssociationRequest(context, 2, NotaryAssociationStatuses.Expired, DateTime.UtcNow);
        await context.SaveChangesAsync();
        var repository = new NotaryAssociationRepository(context);
        await Assert.ThrowsExactlyAsync<NotaryAssociationAlreadyProcessedException>(() =>
            repository.UpdateStatusAsync("user-2", request.Id, NotaryAssociationStatuses.Accepted));
        await Assert.ThrowsExactlyAsync<NotaryAssociationAlreadyProcessedException>(() =>
            repository.UpdateStatusAsync("user-2", request.Id, NotaryAssociationStatuses.Refused));
    }

    [TestMethod]
    public async Task ConcurrentDecisionDoesNotOverwriteFirstDecision()
    {
        var databaseName = Guid.NewGuid().ToString();
        await using var first = await CreateAssociationContext(databaseName);
        var request = AddAssociationRequest(first, 2, NotaryAssociationStatuses.Pending, DateTime.UtcNow);
        await first.SaveChangesAsync();
        first.ChangeTracker.Clear();

        await using var second = CreateContext(databaseName);
        // Le deuxième contexte a lu la demande avant la première décision.
        await second.NotaryAssociations.SingleAsync(r => r.Id == request.Id);
        await new NotaryAssociationRepository(first).UpdateStatusAsync("user-2", request.Id, NotaryAssociationStatuses.Accepted);
        await Assert.ThrowsExactlyAsync<NotaryAssociationAlreadyProcessedException>(() =>
            new NotaryAssociationRepository(second).UpdateStatusAsync("user-2", request.Id, NotaryAssociationStatuses.Refused));
        first.ChangeTracker.Clear();
        Assert.AreEqual(NotaryAssociationStatuses.Accepted, (await first.NotaryAssociations.SingleAsync()).StatusId);
    }

    private static NotaryAssociationEntity AddAssociationRequest(ApplicationDbContext context,
        int notaryId, int status, DateTime date)
    {
        var request = new NotaryAssociationEntity
        {
            Id = Guid.NewGuid(), UtilisateurId = 1, NotaryId = notaryId, BienId = 18,
            StatusId = status, SubmittedAtUtc = date
        };
        context.NotaryAssociations.Add(request);
        return request;
    }

    private static async Task<ApplicationDbContext> CreateAssociationContext(string? databaseName = null)
    {
        var context = CreateContext(databaseName);
        AddReferenceData(context);
        await DatabaseSeeder.SeedNotaryAssociationStatusesAsync(context);
        AddProfile(context, 1, "Martin", false, "client-role", "client@example.test", hasNotaryProfile: false);
        AddProfile(context, 2, "Dubois", true, "notary-role", "notary@example.test");
        AddProfile(context, 3, "Adam", true, "notary-role", "other@example.test");
        context.TypesBien.Add(new TypeBienEntity { Id = 1, Libelle = "Maison" });
        context.TypesTransaction.Add(new TypeTransactionEntity { Id = 1, Libelle = "Vente" });
        context.Biens.Add(new BienEntity
        {
            Id = 18, Titre = "Maison", CodePostal = "4000", Localite = "Liège",
            TypeBienId = 1, TypeTransactionId = 1,
            AnnonceurId = 3, StatutPublication = StatutAnnonce.Publiee
        });
        context.Favoris.Add(new FavoriEntity { UtilisateurId = 1, BienId = 18 });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        return context;
    }

    private static ApplicationDbContext CreateContext(string? databaseName = null) => new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString()).Options);

    private static void AddReferenceData(ApplicationDbContext context)
    {
        context.Provinces.Add(new ProvinceEntity { Id = 1, Libelle = "Liège" });
        context.Roles.Add(new IdentityRole { Id = "notary-role", Name = RoleNames.Notaire });
        context.Roles.Add(new IdentityRole { Id = "client-role", Name = RoleNames.Client });
    }

    private static void AddProfile(ApplicationDbContext context, int id, string name,
        bool verified, string? roleId, string? email, bool hasNotaryProfile = true,
        string firstName = "Claire", bool hasLanguages = true,
        bool hasAddress = true, string? box = "3")
    {
        var identityId = $"user-{id}";
        context.Users.Add(new ApplicationUser { Id = identityId, Email = email });
        if (roleId is not null)
            context.UserRoles.Add(new IdentityUserRole<string> { UserId = identityId, RoleId = roleId });
        context.Utilisateurs.Add(new UtilisateurEntity
        {
            Id = id, IdentityUserId = identityId, Nom = name, Prenom = firstName
        });
        if (!hasNotaryProfile)
            return;

        context.Notaries.Add(new NotaryEntity
        {
            UserId = id, ProvinceId = 1, IsVerified = verified,
            Street = hasAddress ? "Rue de la Station" : null,
            Number = hasAddress ? "12A" : null,
            Box = hasAddress ? box : null,
            PostalCode = hasAddress ? "4000" : null,
            City = hasAddress ? "Liège" : null,
            Description = hasAddress ? "Étude notariale de démonstration." : null,
            Languages = hasLanguages
                ? [new NotaryLanguageEntity { Code = "NL" }, new NotaryLanguageEntity { Code = "FR" }]
                : []
        });
    }
}
