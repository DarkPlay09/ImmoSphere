using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence.Seeders;

/// <summary>
/// Avis et réponses officielles de démonstration (UC9 + UC23), en Development uniquement, avec les comptes de démo existants
/// (<see cref="IdentitySeeder.SeedDemoUsersAsync"/>) : aucun compte n'est créé.
/// <list type="bullet">
/// <item>« Immo Meuse (démo) » : 12 avis reçus par l'agent de démo, dont 5 avec une réponse officielle.</item>
/// <item>« Habitat Mosan (démo) » et « Clés &amp; Quartiers (démo) » : aucun agent, donc aucun avis (état sans note).</item>
/// </list>
/// Idempotent : un avis n'est ajouté que si l'agent n'a pas déjà reçu le même texte du même auteur,
/// et une réponse que si l'avis n'en possède pas déjà une.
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
        new(EmailClient, 5, "Accompagnement clair et réactif pour l'achat de notre appartement à Liège.", new DateTime(2026, 10, 12, 9, 30, 0, DateTimeKind.Utc),
            "Merci chaleureusement pour votre confiance tout au long de votre acquisition. Nous vous souhaitons beaucoup de bonheur dans votre nouvel appartement !",
            new DateTime(2026, 10, 14, 10, 15, 0, DateTimeKind.Utc)),
        new(EmailProprietaire, 4, "Bonne estimation et visites bien organisées, quelques délais de réponse.", new DateTime(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc),
            "Merci pour votre retour constructif. Nous prenons bonne note de votre remarque sur les délais afin d'améliorer encore notre suivi.",
            new DateTime(2026, 8, 5, 9, 0, 0, DateTimeKind.Utc)),
        new(EmailClient, 3, "Suivi correct, mais peu de nouvelles entre les visites.", new DateTime(2026, 5, 20, 10, 15, 0, DateTimeKind.Utc)),
        new(EmailJohn, 5, "Very responsive agent, the whole purchase went smoothly.", new DateTime(2026, 11, 18, 16, 45, 0, DateTimeKind.Utc)),
        new(EmailProprietaire, 4, "Mise en location rapide de notre studio, locataire sérieux trouvé en deux semaines.", new DateTime(2026, 9, 27, 11, 0, 0, DateTimeKind.Utc),
            "Merci pour votre confiance ! Nous sommes ravis d'avoir trouvé rapidement un locataire sérieux pour votre studio.",
            new DateTime(2026, 9, 28, 15, 30, 0, DateTimeKind.Utc)),
        new(EmailJohn, 2, "Visite annulée au dernier moment, puis peu de suivi.", new DateTime(2026, 9, 5, 8, 20, 0, DateTimeKind.Utc)),
        new(EmailClient, 5, "Conseils précieux sur le PEB et les frais de notaire.", new DateTime(2026, 7, 14, 13, 10, 0, DateTimeKind.Utc),
            "Merci beaucoup pour cet avis positif. L'accompagnement technique et administratif fait partie de nos priorités.",
            new DateTime(2026, 7, 16, 11, 0, 0, DateTimeKind.Utc)),
        new(EmailProprietaire, 1, "Prix d'annonce surestimé, le bien est resté longtemps en vente.", new DateTime(2026, 6, 2, 17, 30, 0, DateTimeKind.Utc)),
        new(EmailJohn, 4, "Professional and friendly, good knowledge of the Liège market.", new DateTime(2026, 4, 9, 10, 0, 0, DateTimeKind.Utc)),
        new(EmailClient, 5, "Excellent suivi du compromis jusqu'à l'acte, je recommande.", new DateTime(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc),
            "Merci pour votre recommandation ! Toute notre équipe est ravie d'avoir pu vous accompagner sereinement jusqu'à la signature.",
            new DateTime(2026, 3, 3, 14, 20, 0, DateTimeKind.Utc)),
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
            .Select(a => new { a.Id, a.AuteurId, a.Libelle })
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

        if (nouveaux.Count > 0)
        {
            db.Avis.AddRange(nouveaux);
            await db.SaveChangesAsync();
        }

        await SeedDemoReponsesAsync(db, agentId, profils);
    }

    private static async Task SeedDemoReponsesAsync(
        ApplicationDbContext db,
        int agentId,
        Dictionary<string, int> profils)
    {
        var avisAgent = await db.Avis
            .Where(a => a.UtilisateurEvalueId == agentId)
            .Select(a => new { a.Id, a.AuteurId, a.Libelle })
            .ToListAsync();

        var avisIds = avisAgent.Select(a => a.Id).ToList();
        var dejaRepondus = (await db.ReponsesAvis
            .Where(r => avisIds.Contains(r.AvisId))
            .Select(r => r.AvisId)
            .ToListAsync()).ToHashSet();

        var nouvellesReponses = new List<ReponseAvisEntity>();
        foreach (var demo in AvisAgentDemo.Where(a => a.ReponseTexte is not null && a.ReponseDate is not null))
        {
            int auteurAvisId = profils[demo.EmailAuteur];
            var avis = avisAgent.FirstOrDefault(a => a.AuteurId == auteurAvisId && a.Libelle == demo.Libelle);
            if (avis is null || dejaRepondus.Contains(avis.Id))
            {
                continue;
            }

            nouvellesReponses.Add(new ReponseAvisEntity
            {
                AvisId = avis.Id,
                AuteurId = agentId,
                Texte = demo.ReponseTexte!,
                DatePublication = demo.ReponseDate!.Value,
            });
            dejaRepondus.Add(avis.Id);
        }

        if (nouvellesReponses.Count > 0)
        {
            db.ReponsesAvis.AddRange(nouvellesReponses);
            await db.SaveChangesAsync();
        }
    }

    private sealed record AvisDemo(
        string EmailAuteur,
        int Note,
        string Libelle,
        DateTime DatePublication,
        string? ReponseTexte = null,
        DateTime? ReponseDate = null);
}
