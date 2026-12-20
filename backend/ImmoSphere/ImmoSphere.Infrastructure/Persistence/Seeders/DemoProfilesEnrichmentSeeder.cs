using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence.Seeders;

/// <summary>
/// Complète les profils professionnels de démonstration en développement uniquement (M5 / D9) :
/// champs obligatoires des agents (M3.2), deux agences enrichies (une abonnée, une sans abonnement),
/// couverture d'images sur toutes les annonces et présence des états (à vendre, à louer, vendu, archivé, brouillon).
/// Entièrement idempotent.
/// </summary>
public static class DemoProfilesEnrichmentSeeder
{
    private const string ArchivedDemoTitle = "Atelier réhabilité — Saint-Léonard (archivé démo)";
    private const string RentalDemoTitle = "Appartement 2 chambres meublé — Namur centre (démo)";

    public static async Task SeedAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser>? userManager = null)
    {
        await CompleteAgentRequiredFieldsAsync(db);
        await EnrichDemoAgenciesAsync(db, userManager);
        await EnsureAllListingsHaveImagesAndStatesAsync(db);
    }

    private static async Task CompleteAgentRequiredFieldsAsync(ApplicationDbContext db)
    {
        var defaults = new Dictionary<string, (string Phone, string Enterprise, string Approval)>(StringComparer.OrdinalIgnoreCase)
        {
            ["agent.demo@example.test"] = ("+3242205870", "BE0451.829.304", "IPI-501201"),
            ["agent2.demo@example.test"] = ("+3242205871", "BE0451.829.304", "IPI-501202"),
            ["agent3.demo@example.test"] = ("+3242205872", "BE0834.912.601", "IPI-502301"),
            ["agent4.demo@example.test"] = ("+32470998877", "BE0892.341.765", "IPI-501204"),
        };

        var agents = await db.Utilisateurs
            .Include(u => u.IdentityUser)
            .Where(u => u.IdentityUser.Email != null && defaults.Keys.Contains(u.IdentityUser.Email))
            .ToListAsync();

        foreach (var agent in agents)
        {
            if (agent.IdentityUser.Email is null || !defaults.TryGetValue(agent.IdentityUser.Email, out var info))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(agent.Telephone)) agent.Telephone = info.Phone;
            if (string.IsNullOrWhiteSpace(agent.NumeroEntreprise)) agent.NumeroEntreprise = info.Enterprise;
            if (string.IsNullOrWhiteSpace(agent.NumeroAgrement)) agent.NumeroAgrement = info.Approval;
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnrichDemoAgenciesAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser>? userManager)
    {
        var immoMeuse = await db.Agences.FirstOrDefaultAsync(a => a.Nom == "Immo Meuse (démo)");
        if (immoMeuse is not null)
        {
            immoMeuse.FormeJuridique ??= "SRL";
            immoMeuse.Region ??= "WALLONIE";
            immoMeuse.AnneeFondation ??= 2012;
            immoMeuse.NumeroIpi ??= "IPI-501201";
            immoMeuse.Bce ??= "BE0451.829.304";
            immoMeuse.Horaires ??= "Lun–Ven 09:00–18:00 · Sam 09:30–13:00";
            immoMeuse.Mail ??= "contact@immo-meuse.example.test";
            immoMeuse.NumeroTel ??= "+32 4 220 58 70";
            immoMeuse.LienPlateforme ??= "https://immo-meuse.example.test";
            if (immoMeuse.Services.Count == 0)
            {
                immoMeuse.Services =
                [
                    "VENTE",
                    "LOCATION",
                    "ESTIMATION",
                    "VISITES_VIRTUELLES",
                    "ACCOMPAGNEMENT_NOTARIAL",
                    "PHOTOS_PRO",
                    "CERTIFICAT_PEB",
                ];
            }

            if (immoMeuse.Langues.Count == 0) immoMeuse.Langues = ["fr", "en", "nl"];
            if (immoMeuse.Typologies.Count == 0) immoMeuse.Typologies = ["APPARTEMENTS", "MAISONS_DE_MAITRE", "PROJETS_NEUFS"];
            if (immoMeuse.Perimetres.Count == 0) immoMeuse.Perimetres = ["Liège", "Seraing", "Herstal", "Chaudfontaine"];
            if (string.IsNullOrWhiteSpace(immoMeuse.Description) || !immoMeuse.Description.Contains("##"))
            {
                immoMeuse.Description =
                    "## Votre partenaire immobilier en région liégeoise\n\n" +
                    "Immo Meuse accompagne propriétaires et acquéreurs depuis plus de dix ans avec transparence, estimation précise et suivi notarial complet.\n\n" +
                    "## Visite de notre agence en vidéo\n\n" +
                    "https://www.youtube.com/watch?v=dQw4w9WgXcQ";
            }
        }

        // Seconde agence complète (sans abonnement actif) pour tester les écrans non-Premium.
        var habitatMosan = await db.Agences.FirstOrDefaultAsync(a => a.Nom == "Habitat Mosan (démo)");
        if (habitatMosan is not null)
        {
            habitatMosan.FormeJuridique ??= "SRL";
            habitatMosan.Region ??= "WALLONIE";
            habitatMosan.AnneeFondation ??= 2018;
            habitatMosan.NumeroIpi ??= "IPI-502301";
            habitatMosan.Bce ??= "BE0834.912.601";
            habitatMosan.Horaires ??= "Lun–Ven 09:00–17:30";
            habitatMosan.Mail ??= "bonjour@habitat-mosan.example.test";
            habitatMosan.NumeroTel ??= "+32 81 22 45 10";
            habitatMosan.LienPlateforme ??= "https://habitat-mosan.example.test";
            if (habitatMosan.Services.Count == 0)
            {
                habitatMosan.Services = ["VENTE", "LOCATION", "GESTION_LOCATIVE", "ESTIMATION", "ETAT_DES_LIEUX"];
            }

            if (habitatMosan.Langues.Count == 0) habitatMosan.Langues = ["fr", "nl"];
            if (habitatMosan.Typologies.Count == 0) habitatMosan.Typologies = ["APPARTEMENTS", "COMMERCES"];
            if (habitatMosan.Perimetres.Count == 0) habitatMosan.Perimetres = ["Namur", "Jambes", "Wépion"];
            if (string.IsNullOrWhiteSpace(habitatMosan.Description) || !habitatMosan.Description.Contains("##"))
            {
                habitatMosan.Description =
                    "## Spécialistes du marché namurois\n\n" +
                    "Habitat Mosan vous conseille pour la vente, la location et la gestion locative dans toute la province de Namur.";
            }

            // Attache agent3 comme gestionnaire de cette seconde agence (sans abonnement) pour tester les deux profils.
            var agent3 = await db.Utilisateurs
                .Include(u => u.IdentityUser)
                .FirstOrDefaultAsync(u => u.IdentityUser.Email == "agent3.demo@example.test");
            if (agent3 is not null && agent3.AgenceId != habitatMosan.Id)
            {
                agent3.AgenceId = habitatMosan.Id;
                if (userManager is not null && !await userManager.IsInRoleAsync(agent3.IdentityUser, RoleNames.AgentGestionnaire))
                {
                    await userManager.AddToRoleAsync(agent3.IdentityUser, RoleNames.AgentGestionnaire);
                }
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureAllListingsHaveImagesAndStatesAsync(ApplicationDbContext db)
    {
        var biensWithoutImages = await db.Biens
            .Where(b => !b.Images.Any())
            .Select(b => b.Id)
            .ToListAsync();

        if (biensWithoutImages.Count > 0)
        {
            foreach (int bienId in biensWithoutImages)
            {
                db.Images.Add(new ImageEntity
                {
                    BienId = bienId,
                    Chemin = "/images/properties/demo/maison.png",
                    Ordre = 0,
                });
            }

            await db.SaveChangesAsync();
        }

        var agent1 = await db.Utilisateurs
            .FirstOrDefaultAsync(u => u.IdentityUser.Email == "agent.demo@example.test");
        var typeMaison = await db.TypesBien.FirstOrDefaultAsync(t => t.Libelle == "Maison");
        var typeAppart = await db.TypesBien.FirstOrDefaultAsync(t => t.Libelle == "Appartement") ?? typeMaison;
        var vente = await db.TypesTransaction.FirstOrDefaultAsync(t => t.Libelle == "Vendre");
        var location = await db.TypesTransaction.FirstOrDefaultAsync(t => t.Libelle == "Louer") ?? vente;
        var disponible = await db.EtatsVente.FirstOrDefaultAsync(e => e.Libelle == EtatsCommerciauxBien.Disponible);

        if (agent1 is not null && typeMaison is not null && vente is not null)
        {
            if (!await db.Biens.AnyAsync(b => b.Titre == ArchivedDemoTitle))
            {
                var archived = new BienEntity
                {
                    AnnonceurId = agent1.Id,
                    TypeBienId = typeMaison.Id,
                    TypeTransactionId = vente.Id,
                    EtatVenteId = disponible?.Id,
                    Titre = ArchivedDemoTitle,
                    Description = "Ancien atelier reconverti, retiré du marché (exemple d'annonce archivée).",
                    Rue = "Rue Saint-Léonard",
                    Numero = "84",
                    CodePostal = "4000",
                    Localite = "Liège",
                    Prix = 265000,
                    SurfaceHab = 140,
                    NbChambres = 2,
                    StatutPublication = StatutAnnonce.Retiree,
                    DatePublication = DateTime.UtcNow.AddDays(-45),
                };
                archived.Images.Add(new ImageEntity { Chemin = "/images/properties/demo/duplex.png", Ordre = 0 });
                db.Biens.Add(archived);
            }

            if (typeAppart is not null && location is not null
                && !await db.Biens.AnyAsync(b => b.Titre == RentalDemoTitle))
            {
                var rental = new BienEntity
                {
                    AnnonceurId = agent1.Id,
                    TypeBienId = typeAppart.Id,
                    TypeTransactionId = location.Id,
                    EtatVenteId = disponible?.Id,
                    Titre = RentalDemoTitle,
                    Description = "Appartement lumineux au cœur de Namur, proche de la gare et des commerces.",
                    Rue = "Rue de Fer",
                    Numero = "22",
                    CodePostal = "5000",
                    Localite = "Namur",
                    Prix = 980,
                    SurfaceHab = 82,
                    NbChambres = 2,
                    StatutPublication = StatutAnnonce.Publiee,
                    DatePublication = DateTime.UtcNow.AddDays(-5),
                };
                rental.Images.Add(new ImageEntity { Chemin = "/images/properties/demo/appartement.png", Ordre = 0 });
                rental.Images.Add(new ImageEntity { Chemin = "/images/properties/demo/appartement-lumineux.jpg", Ordre = 1 });
                db.Biens.Add(rental);
            }
        }

        await db.SaveChangesAsync();
    }
}
