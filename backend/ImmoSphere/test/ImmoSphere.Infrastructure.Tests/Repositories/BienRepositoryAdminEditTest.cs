using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class BienRepositoryAdminEditTest
{
    [TestMethod]
    public async Task AdminCanReadAndUpdateAgencyListingWithAuditLogWhileUnauthorizedRolesAreRejected()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new ApplicationDbContext(options);

        db.Roles.AddRange(
            new IdentityRole { Id = "r-admin", Name = RoleNames.Administrateur },
            new IdentityRole { Id = "r-client", Name = RoleNames.Client },
            new IdentityRole { Id = "r-notaire", Name = RoleNames.Notaire },
            new IdentityRole { Id = "r-agent", Name = RoleNames.AgentImmobilier },
            new IdentityRole { Id = "r-gestionnaire", Name = RoleNames.AgentGestionnaire });

        db.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = "admin-id", RoleId = "r-admin" },
            new IdentityUserRole<string> { UserId = "client-id", RoleId = "r-client" },
            new IdentityUserRole<string> { UserId = "notaire-id", RoleId = "r-notaire" },
            new IdentityUserRole<string> { UserId = "other-agent-id", RoleId = "r-agent" },
            new IdentityUserRole<string> { UserId = "other-manager-id", RoleId = "r-gestionnaire" });

        db.Agences.AddRange(
            new AgenceEntity { Id = 10, Nom = "Agence A" },
            new AgenceEntity { Id = 20, Nom = "Agence B" });

        db.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = 1, IdentityUserId = "owner-agent-id", Prenom = "Noah", Nom = "Lambert", AgenceId = 10 },
            new UtilisateurEntity { Id = 2, IdentityUserId = "admin-id", Prenom = "Alex", Nom = "Admin" },
            new UtilisateurEntity { Id = 3, IdentityUserId = "client-id", Prenom = "Emma", Nom = "Client" },
            new UtilisateurEntity { Id = 4, IdentityUserId = "notaire-id", Prenom = "Alice", Nom = "Notaire" },
            new UtilisateurEntity { Id = 5, IdentityUserId = "other-agent-id", Prenom = "Paul", Nom = "Autre", AgenceId = 20 },
            new UtilisateurEntity { Id = 6, IdentityUserId = "other-manager-id", Prenom = "Marc", Nom = "AutreGest", AgenceId = 20 });

        db.TypesBien.Add(new TypeBienEntity { Id = 1, Libelle = "Maison" });
        db.TypesTransaction.Add(new TypeTransactionEntity { Id = 1, Libelle = "Vendre" });
        db.Biens.Add(new BienEntity
        {
            Id = 100,
            AnnonceurId = 1,
            TypeBienId = 1,
            TypeTransactionId = 1,
            Titre = "Maison initiale",
            StatutPublication = StatutAnnonce.Publiee
        });
        await db.SaveChangesAsync();

        var logger = new CapturingLogger<BienRepository>();
        var repository = new BienRepository(db, logger);

        var modification = new ModificationBrouillonBien
        {
            Titre = "Maison corrigée par admin",
            TypeBienId = 1,
            TypeTransactionId = 1
        };

        // Client, notaire, agent et gestionnaire d'une autre agence sont tous refusés (Interdit → 403).
        Assert.AreEqual(StatutModificationBrouillonBien.Interdit,
            await repository.UpdateDraftAsync("client-id", 100, modification, CancellationToken.None));
        Assert.AreEqual(StatutModificationBrouillonBien.Interdit,
            await repository.UpdateDraftAsync("notaire-id", 100, modification, CancellationToken.None));
        Assert.AreEqual(StatutModificationBrouillonBien.Interdit,
            await repository.UpdateDraftAsync("other-agent-id", 100, modification, CancellationToken.None));
        Assert.AreEqual(StatutModificationBrouillonBien.Interdit,
            await repository.UpdateDraftAsync("other-manager-id", 100, modification, CancellationToken.None));

        // L'administrateur peut consulter et modifier l'annonce avec trace structurée (admin, bien, agence).
        var draft = await repository.GetDraftAsync("admin-id", 100, CancellationToken.None);
        Assert.IsNotNull(draft);
        Assert.AreEqual("Maison initiale", draft.Titre);

        var updateResult = await repository.UpdateDraftAsync("admin-id", 100, modification, CancellationToken.None);
        Assert.AreEqual(StatutModificationBrouillonBien.Modifie, updateResult);

        var updated = await db.Biens.AsNoTracking().SingleAsync(b => b.Id == 100);
        Assert.AreEqual("Maison corrigée par admin", updated.Titre);

        Assert.IsTrue(
            logger.Messages.Any(m => m.Contains("100") && m.Contains("admin-id") && m.Contains("10")),
            "Une trace Serilog contenant l'identifiant du bien, de l'administrateur et de l'agence est attendue.");
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }
    }
}
