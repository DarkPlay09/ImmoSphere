using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence.Seeders;

/// <summary>
/// Avis de démonstration (UC9) reçus par l'agent de démo, rattaché à « Immo Meuse (démo) ».
/// À appeler après <see cref="IdentitySeeder.SeedDemoUsersAsync"/> : les avis dépendent des comptes de démo.
/// Idempotent : rien n'est ajouté si l'agent a déjà reçu des avis ou si un compte manque.
/// </summary>
public static class AvisSeeder
{
    private const string EmailAgent = "agent.demo@example.test";
    private const string EmailProprietaire = "proprietaire.demo@example.test";
    private const string EmailClient = "client.demo@example.test";

    public static async Task SeedDemoAvisAsync(ApplicationDbContext db)
    {
        var profils = await db.Utilisateurs
            .Where(u => u.IdentityUser.Email == EmailAgent
                        || u.IdentityUser.Email == EmailProprietaire
                        || u.IdentityUser.Email == EmailClient)
            .Select(u => new { u.Id, u.IdentityUser.Email })
            .ToDictionaryAsync(u => u.Email!, u => u.Id);

        if (!profils.TryGetValue(EmailAgent, out int agentId)
            || !profils.TryGetValue(EmailProprietaire, out int proprietaireId)
            || !profils.TryGetValue(EmailClient, out int clientId)
            || await db.Avis.AnyAsync(a => a.UtilisateurEvalueId == agentId))
        {
            return;
        }

        db.Avis.AddRange(
            Avis(clientId, agentId, 5, "Accompagnement clair et réactif pour l'achat de notre appartement à Liège.", new DateTime(2026, 10, 12, 9, 30, 0, DateTimeKind.Utc)),
            Avis(proprietaireId, agentId, 4, "Bonne estimation et visites bien organisées, quelques délais de réponse.", new DateTime(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc)),
            Avis(clientId, agentId, 3, "Suivi correct, mais peu de nouvelles entre les visites.", new DateTime(2026, 5, 20, 10, 15, 0, DateTimeKind.Utc)));

        await db.SaveChangesAsync();
    }

    private static AvisEntity Avis(int auteurId, int agentId, int note, string libelle, DateTime datePublication) => new()
    {
        AuteurId = auteurId,
        UtilisateurEvalueId = agentId,
        NbEtoiles = note,
        Libelle = libelle,
        DatePublication = datePublication,
    };
}
