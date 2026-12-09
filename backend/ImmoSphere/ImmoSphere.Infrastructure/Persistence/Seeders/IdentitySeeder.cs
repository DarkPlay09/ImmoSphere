using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence.Seeders;

public static class IdentitySeeder
{
    public const string EmailProprietaireDemo = "proprietaire.demo@example.test";
    public const string EmailAgentDemo = "agent.demo@example.test";

    /// <summary>Agents immobiliers de l'agence de démonstration (UC26, page « Équipe »).</summary>
    public static readonly string[] EmailsEquipeAgentDemo =
        ["agent2.demo@example.test", "agent3.demo@example.test"];

    /// <summary>Professionnel sans agence, à rattacher depuis la page « Équipe » (UC27).</summary>
    public const string EmailAgentSansAgenceDemo = "agent4.demo@example.test";

    // Rôles fonctionnels, insérés par Identity (AspNetRoles), pas dans l'ancienne table 'role'.
    public static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var roleName in RoleNames.Tous)
        {
            if (await roleManager.RoleExistsAsync(roleName))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            EnsureSucceeded(result, $"Création du rôle {roleName}");
        }
    }

    // Appeler UNIQUEMENT en Development et si DemoSeed:Password est défini localement.
    // Les comptes ont des adresses example.test et ne doivent pas être utilisés en production.
    public static async Task SeedDemoUsersAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext db,
        string? demoPassword)
    {
        if (string.IsNullOrWhiteSpace(demoPassword))
            return; // Les rôles ont quand même été créés par SeedRolesAsync.

        await EnsureUserAsync(userManager, db,
            EmailProprietaireDemo, demoPassword,
            "Martin", "Léa", RoleNames.Client);

        await EnsureUserAsync(userManager, db,
            EmailAgentDemo, demoPassword,
            "Lambert", "Noah", RoleNames.AgentImmobilier);
        // L'agent de démonstration gère aussi son agence (UC26, espace de gestion).
        await EnsureUserAsync(userManager, db,
            EmailAgentDemo, demoPassword,
            "Lambert", "Noah", RoleNames.AgentGestionnaire);
        await EnsureUserAsync(userManager, db,
            EmailsEquipeAgentDemo[0], demoPassword,
            "Renard", "Claire", RoleNames.AgentImmobilier);
        await EnsureUserAsync(userManager, db,
            EmailsEquipeAgentDemo[1], demoPassword,
            "Masset", "Julien", RoleNames.AgentImmobilier);
        await EnsureUserAsync(userManager, db,
            EmailAgentSansAgenceDemo, demoPassword,
            "Laurent", "Antoine", RoleNames.AgentImmobilier);

        await EnsureUserAsync(userManager, db,
            "client.demo@example.test", demoPassword,
            "Dubois", "Emma", RoleNames.Client);
        await EnsureUserAsync(userManager, db,
            "john.doe@gmail.com", demoPassword,
            "Doe", "John", RoleNames.Client);

    }

    public static async Task SeedDemoNotariesAsync(UserManager<ApplicationUser> userManager,
        ApplicationDbContext db, string password)
    {
        foreach (var (email, nom, prenom) in new[]
        {
            ("notaire.liege@example.test", "Demo-Liege", "Alice"),
            ("notaire.namur@example.test", "Demo-Namur", "Benoit"),
            ("notaire.mons@example.test", "Demo-Mons", "Claire")
        })
        {
            var profil = await EnsureUserAsync(userManager, db, email, password, nom, prenom, RoleNames.Notaire);
            if (!await db.Notaries.AnyAsync(n => n.UserId == profil.Id))
            {
                db.Notaries.Add(new NotaryEntity { UserId = profil.Id });
                await db.SaveChangesAsync();
            }
        }

        var adminProfil = await EnsureUserAsync(userManager, db, "admin.notaires@example.test", password,
            "Demo-Admin", "Alex", RoleNames.Administrateur);
        if (!await db.UserClaims.AnyAsync(c =>
                c.UserId == adminProfil.IdentityUserId && c.ClaimType == AdminClaimTypes.DateAttributionAdmin))
        {
            db.UserClaims.Add(new IdentityUserClaim<string>
            {
                UserId = adminProfil.IdentityUserId,
                ClaimType = AdminClaimTypes.DateAttributionAdmin,
                ClaimValue = DateTimeOffset.UtcNow.ToString("O"),
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task<UtilisateurEntity> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext db,
        string email, string password, string nom, string prenom, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true // Démonstration locale uniquement.
            };
            EnsureSucceeded(await userManager.CreateAsync(user, password),
                $"Création de l'utilisateur {email}");
        }

        if (!await userManager.IsInRoleAsync(user, role))
            EnsureSucceeded(await userManager.AddToRoleAsync(user, role),
                $"Attribution du rôle {role} à {email}");

        var profil = await db.Utilisateurs
            .SingleOrDefaultAsync(p => p.IdentityUserId == user.Id);
        if (profil is not null)
            return profil;

        profil = new UtilisateurEntity
        {
            IdentityUserId = user.Id,
            Nom = nom,
            Prenom = prenom
        };
        db.Utilisateurs.Add(profil);
        await db.SaveChangesAsync();
        return profil;
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (result.Succeeded)
            return;
        throw new InvalidOperationException($"{operation} : " +
            string.Join(" ; ", result.Errors.Select(e => e.Description)));
    }
}
