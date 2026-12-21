using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Services;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class NotaryReviewsRepositoryTest
{
    [TestMethod]
    public async Task EligibilityDuplicateReviewNotaryReplyAndUnauthorizedRoleAreEnforced()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new ApplicationDbContext(options);

        db.Roles.AddRange(
            new IdentityRole { Id = "r-notaire", Name = RoleNames.Notaire },
            new IdentityRole { Id = "r-client", Name = RoleNames.Client });

        db.Users.AddRange(
            new ApplicationUser { Id = "notary-1", Email = "notary1@example.test", EmailConfirmed = true },
            new ApplicationUser { Id = "notary-2", Email = "notary2@example.test", EmailConfirmed = true },
            new ApplicationUser { Id = "client-ok", Email = "clientok@example.test", EmailConfirmed = true },
            new ApplicationUser { Id = "client-no", Email = "clientno@example.test", EmailConfirmed = true });

        db.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = "notary-1", RoleId = "r-notaire" },
            new IdentityUserRole<string> { UserId = "notary-2", RoleId = "r-notaire" },
            new IdentityUserRole<string> { UserId = "client-ok", RoleId = "r-client" },
            new IdentityUserRole<string> { UserId = "client-no", RoleId = "r-client" });

        db.Provinces.Add(new ProvinceEntity { Id = 1, Libelle = "Liège" });
        db.NotaryAssociationStatuses.Add(new NotaryAssociationStatusEntity
        {
            Id = NotaryAssociationStatuses.Accepted,
            Libelle = "Accepté",
        });

        db.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = 1, IdentityUserId = "notary-1", Prenom = "Alice", Nom = "Notaire" },
            new UtilisateurEntity { Id = 2, IdentityUserId = "notary-2", Prenom = "Bob", Nom = "AutreNotaire" },
            new UtilisateurEntity { Id = 3, IdentityUserId = "client-ok", Prenom = "Emma", Nom = "Dubois" },
            new UtilisateurEntity { Id = 4, IdentityUserId = "client-no", Prenom = "Paul", Nom = "Inconnu" });

        db.Notaries.AddRange(
            new NotaryEntity { UserId = 1, ProvinceId = 1, IsVerified = true },
            new NotaryEntity { UserId = 2, ProvinceId = 1, IsVerified = true });

        db.NotaryAssociations.Add(new NotaryAssociationEntity
        {
            Id = Guid.NewGuid(),
            UtilisateurId = 3,
            NotaryId = 1,
            BienId = 1,
            StatusId = NotaryAssociationStatuses.Accepted,
            SubmittedAtUtc = DateTime.UtcNow,
        });

        await db.SaveChangesAsync();

        var repo = new NotaryReviewsRepository(db);
        var service = new NotaryReviewsService(repo);

        // 1. Client sans dossier accepté -> non éligible (403)
        var noEligibility = await service.GetEligibilityAsync("client-no", "notary-1");
        Assert.IsFalse(noEligibility.CanReview);
        var notEligibleEx = await Assert.ThrowsExactlyAsync<NotaryReviewException>(() =>
            service.CreateReviewAsync("client-no", "notary-1", 5, "Excellent !"));
        Assert.AreEqual(NotaryReviewErrorCode.NotEligible, notEligibleEx.Code);

        // 2. Client avec dossier accepté -> éligible et peut publier
        var okEligibility = await service.GetEligibilityAsync("client-ok", "notary-1");
        Assert.IsTrue(okEligibility.CanReview);
        var created = await service.CreateReviewAsync("client-ok", "notary-1", 5, "Accompagnement rigoureux.");
        Assert.AreEqual(5, created.Note);
        Assert.AreEqual("Emma D.", created.NomAuteur);

        // 3. Double avis par le même client -> refusé (409)
        var duplicateEx = await Assert.ThrowsExactlyAsync<NotaryReviewException>(() =>
            service.CreateReviewAsync("client-ok", "notary-1", 4, "Second avis"));
        Assert.AreEqual(NotaryReviewErrorCode.AlreadyReviewed, duplicateEx.Code);

        // 4. Rôle non autorisé (client) tentant de répondre -> refusé (403)
        var roleEx = await Assert.ThrowsExactlyAsync<NotaryReviewException>(() =>
            service.PublishReplyAsync("client-ok", created.Id, "Merci"));
        Assert.AreEqual(NotaryReviewErrorCode.NotaryRequired, roleEx.Code);

        // 5. Autre notaire tentant de répondre à un avis qui n'est pas le sien -> refusé (404)
        var otherNotaryEx = await Assert.ThrowsExactlyAsync<NotaryReviewException>(() =>
            service.PublishReplyAsync("notary-2", created.Id, "Merci"));
        Assert.AreEqual(NotaryReviewErrorCode.ReviewNotFound, otherNotaryEx.Code);

        // 6. Le notaire concerné publie et modifie sa réponse
        var reply = await service.PublishReplyAsync("notary-1", created.Id, "Merci pour votre confiance.");
        Assert.AreEqual("Merci pour votre confiance.", reply.Texte);

        var updatedReply = await service.UpdateReplyAsync("notary-1", created.Id, "Merci chaleureusement !");
        Assert.AreEqual("Merci chaleureusement !", updatedReply.Texte);
        Assert.IsNotNull(updatedReply.DateModification);
    }
}
