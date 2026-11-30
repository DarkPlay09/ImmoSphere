using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence.Seeders;

/// <summary>
/// Avis de démonstration (UC9), en Development uniquement, avec les comptes de démo existants
/// (<see cref="IdentitySeeder.SeedDemoUsersAsync"/>) : aucun compte n'est créé.
/// <list type="bullet">
/// <item>« Immo Meuse (démo) » : 12 avis reçus par l'agent de démo, soit deux pages (« Voir plus d'avis »).</item>
/// <item>« Habitat Mosan (démo) » et « Clés & Quartiers (démo) » : aucun agent, donc aucun avis (état sans note).</item>
/// </list>
/// Idempotent : un avis n'est ajouté que si l'agent n'a pas déjà reçu le même texte du même auteur.
/// Rien n'est fait si un compte de démo manque.
/// </summary>
public static class AvisSeeder
{
    public const string EmailAgent = "agent.demo@example.test";
    public const string EmailProprietaire = "proprietaire.demo@example.test";
    public const string EmailClient = "client.demo@example.test";
    public const string EmailJohn = "john.doe@gmail.com";

    /// <summary>Avis reçus par l'agent de démo : notes de 1 à 5, dates passées et variées.</summary>
    private static readonly AvisDemo[] AvisAgentDemo =
    [
        new(EmailClient, 5, "Accompagnement clair et réactif pour l'achat de notre appartement à Liège.", new DateTime(2026, 10, 12, 9, 30, 0, DateTimeKind.Utc)),
        new(EmailProprietaire, 4, "Bonne estimation et visites bien organisées, quelques délais de réponse.", new DateTime(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc)),
        new(EmailClient, 3, "Suivi correct, mais peu de nouvelles entre les visites.", new DateTime(2026, 5, 20, 10, 15, 0, DateTimeKind.Utc)),
        new(EmailJohn, 5, "Very responsive agent, the whole purchase went smoothly.", new DateTime(2026, 11, 18, 16, 45, 0, DateTimeKind.Utc)),
        new(EmailProprietaire, 4, "Mise en location rapide de notre studio, locataire sérieux trouvé en deux semaines.", new DateTime(2026, 9, 27, 11, 0, 0, DateTimeKind.Utc)),
        new(EmailJohn, 2, "Visite annulée au dernier moment, puis peu de suivi.", new DateTime(2026, 9, 5, 8, 20, 0, DateTimeKind.Utc)),
        new(EmailClient, 5, "Conseils précieux sur le PEB et les frais de notaire.", new DateTime(2026, 7, 14, 13, 10, 0, DateTimeKind.Utc)),
        new(EmailProprietaire, 1, "Prix d'annonce surestimé, le bien est resté longtemps en vente.", new DateTime(2026, 6, 2, 17, 30, 0, DateTimeKind.Utc)),
        new(EmailJohn, 4, "Professional and friendly, good knowledge of the Liège market.", new DateTime(2026, 4, 9, 10, 0, 0, DateTimeKind.Utc)),
        new(EmailClient, 5, "Excellent suivi du compromis jusqu'à l'acte, je recommande.", new DateTime(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc)),
        new(EmailProprietaire, 3, "Service correct, communication parfois lente.", new DateTime(2026, 1, 22, 15, 40, 0, DateTimeKind.Utc)),
        new(EmailJohn, 4, "Good follow-up and clear explanations.", new DateTime(2025, 12, 8, 12, 0, 0, DateTimeKind.Utc)),
    ];

    public static async Task SeedDemoAvisAsync(ApplicationDbContext db)
    {
        string[] emails = [EmailAgent, EmailProprietaire, EmailClient, EmailJohn];
        var profils = await db.Utilisateurs
            .Where(u => emails.Contains(u.IdentityUser.Email!))
            .Select(u => new { u.Id, u.IdentityUser.Email })
            .ToDictionaryAsync(u => u.Email!, u => u.Id);

        if (emails.Any(email => !profils.ContainsKey(email)))
        {
            return;
        }

        int agentId = profils[EmailAgent];
        var existants = await db.Avis
            .Where(a => a.UtilisateurEvalueId == agentId)
            .Select(a => new { a.AuteurId, a.Libelle })
            .ToListAsync();

        var nouveaux = AvisAgentDemo
            .Where(avis => !existants.Any(e => e.AuteurId == profils[avis.EmailAuteur] && e.Libelle == avis.Libelle))
            .Select(avis => new AvisEntity
            {
                AuteurId = profils[avis.EmailAuteur],
                UtilisateurEvalueId = agentId,
                NbEtoiles = avis.Note,
                Libelle = avis.Libelle,
                DatePublication = avis.DatePublication,
            })
            .ToList();

        if (nouveaux.Count == 0)
        {
            return;
        }

        db.Avis.AddRange(nouveaux);
        await db.SaveChangesAsync();
    }

    private sealed record AvisDemo(string EmailAuteur, int Note, string Libelle, DateTime DatePublication);
}
