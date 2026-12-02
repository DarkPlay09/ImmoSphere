using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence.Seeders;

/// <summary>
/// Ventes de démonstration (UC13), en Development uniquement : aucun cas d'utilisation n'enregistre encore
/// l'acheteur d'un bien vendu, les ventes n'existent donc que par ce seeder.
/// Le compte client de démo achète trois biens de démo déjà seedés ; le vendeur est celui qui a publié le bien.
/// Une vente a déjà son avis, les deux autres attendent le leur.
/// Idempotent : une vente (et son avis) n'est créée que si le client n'a pas encore acheté ce bien.
/// Rien n'est fait si le compte client, un bien ou son vendeur manque.
/// </summary>
public static class VenteSeeder
{
    public const string BienAvecAvis = "Maison 3 chambres avec jardin à Liège (démo)";
    public const string BienSansAvis1 = "Villa 4 façades à Spa (démo)";
    public const string BienSansAvis2 = "Maison mitoyenne à Seraing (démo)";

    private static readonly VenteDemo[] VentesClientDemo =
    [
        new(BienAvecAvis, new DateTime(2026, 6, 15, 10, 0, 0, DateTimeKind.Utc),
            new AvisDemo(5, "Vente rapide et transparente, la maison correspond en tout point à l'annonce.",
                new DateTime(2026, 9, 12, 9, 30, 0, DateTimeKind.Utc))),
        new(BienSansAvis1, new DateTime(2026, 8, 20, 14, 0, 0, DateTimeKind.Utc), null),
        new(BienSansAvis2, new DateTime(2026, 10, 5, 11, 0, 0, DateTimeKind.Utc), null),
    ];

    public static async Task SeedDemoVentesAsync(ApplicationDbContext db)
    {
        int? clientId = await db.Utilisateurs
            .Where(u => u.IdentityUser.Email == AvisSeeder.EmailClient)
            .Select(u => (int?)u.Id)
            .SingleOrDefaultAsync();

        string[] titres = VentesClientDemo.Select(vente => vente.TitreBien).ToArray();
        var biens = await db.Biens
            .Where(b => b.Titre != null && titres.Contains(b.Titre))
            .Select(b => new
            {
                b.Id,
                Titre = b.Titre!,
                VendeurId = b.AnnonceurId
            })
            .ToDictionaryAsync(b => b.Titre);

        if (clientId is null || biens.Count != titres.Length)
        {
            return;
        }

        var biensDejaAchetes = await db.Ventes
            .Where(v => v.AcheteurId == clientId)
            .Select(v => v.BienId)
            .ToListAsync();

        foreach (var demo in VentesClientDemo.Where(demo => !biensDejaAchetes.Contains(biens[demo.TitreBien].Id)))
        {
            var bien = biens[demo.TitreBien];
            var vente = new VenteEntity
            {
                BienId = bien.Id,
                AcheteurId = clientId.Value,
                VendeurId = bien.VendeurId,
                DateVente = demo.DateVente,
            };
            db.Ventes.Add(vente);

            if (demo.Avis is { } avis)
            {
                db.Avis.Add(new AvisEntity
                {
                    Vente = vente,
                    AuteurId = clientId.Value,
                    UtilisateurEvalueId = bien.VendeurId,
                    NbEtoiles = avis.Note,
                    Libelle = avis.Libelle,
                    DatePublication = avis.DatePublication,
                });
            }
        }

        await db.SaveChangesAsync();
    }

    private sealed record AvisDemo(int Note, string Libelle, DateTime DatePublication);

    private sealed record VenteDemo(string TitreBien, DateTime DateVente, AvisDemo? Avis);
}
