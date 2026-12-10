using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence.Seeders;

/// <summary>
/// Première version publiée des conditions d'utilisation (UC 36) en 4 langues, pour que la page
/// publique du pied de page ait un contenu. Idempotent : ne fait rien si une version existe déjà.
/// Texte de démonstration, à remplacer par l'administrateur.
/// </summary>
public static class ConditionsUtilisationSeeder
{
    private static readonly Dictionary<string, string> Textes = new()
    {
        ["fr"] = """
                 1. Objet
                 Les présentes conditions encadrent l'utilisation de la plateforme ImmoSphere.

                 2. Comptes
                 Chaque utilisateur est responsable de l'exactitude des informations de son compte.

                 3. Annonces et avis
                 Les contenus publiés doivent être exacts et respectueux. ImmoSphere peut retirer tout contenu contraire à ces conditions.
                 """,
        ["en"] = """
                 1. Purpose
                 These terms govern the use of the ImmoSphere platform.

                 2. Accounts
                 Each user is responsible for the accuracy of their account information.

                 3. Listings and reviews
                 Published content must be accurate and respectful. ImmoSphere may remove any content that breaches these terms.
                 """,
        ["de"] = """
                 1. Gegenstand
                 Diese Bedingungen regeln die Nutzung der Plattform ImmoSphere.

                 2. Konten
                 Jede Person ist für die Richtigkeit der Angaben in ihrem Konto verantwortlich.

                 3. Anzeigen und Bewertungen
                 Veröffentlichte Inhalte müssen korrekt und respektvoll sein. ImmoSphere kann Inhalte entfernen, die gegen diese Bedingungen verstoßen.
                 """,
        ["nl"] = """
                 1. Voorwerp
                 Deze voorwaarden regelen het gebruik van het platform ImmoSphere.

                 2. Accounts
                 Elke gebruiker is verantwoordelijk voor de juistheid van de gegevens van zijn account.

                 3. Advertenties en beoordelingen
                 Gepubliceerde inhoud moet juist en respectvol zijn. ImmoSphere kan inhoud verwijderen die in strijd is met deze voorwaarden.
                 """,
    };

    public static async Task SeedAsync(ApplicationDbContext db)
    {
        if (await db.VersionsConditionsUtilisation.AnyAsync())
        {
            return;
        }

        var date = new DateTime(2026, 9, 1, 8, 0, 0, DateTimeKind.Utc);
        var version = new VersionConditionsUtilisationEntity
        {
            DateCreationUtc = date,
            DateModificationUtc = date,
            DatePublicationUtc = date,
        };

        foreach (var (langue, contenu) in Textes)
        {
            version.Traductions.Add(new TraductionConditionsUtilisationEntity { CodeLangue = langue, Contenu = contenu });
        }

        db.VersionsConditionsUtilisation.Add(version);
        await db.SaveChangesAsync();
    }
}
