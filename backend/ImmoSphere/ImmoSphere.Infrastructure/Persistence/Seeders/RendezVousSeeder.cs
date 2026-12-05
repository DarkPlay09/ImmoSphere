using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence.Seeders;

/// <summary>
/// Demandes de visite et rendez-vous de démonstration (UC26, US 26.4 et 26.5), en Development uniquement.
/// Crée des créneaux réservés et des rendez-vous variés (à traiter, confirmés, passé, annulé) sur les
/// biens publiés de l'agence de démonstration « Immo Meuse (démo) ».
/// Idempotent : n'insère rien dès qu'au moins un rendez-vous existe déjà sur les biens de cette agence.
/// </summary>
public static class RendezVousSeeder
{
    private const string EmailClient1 = "client.demo@example.test";
    private const string EmailClient2 = "john.doe@gmail.com";

    private static readonly RendezVousDemo[] RendezVousInitiaux =
    [
        new("Appartement 2 chambres à Liège-Centre (démo)", EmailClient1, 3, new TimeOnly(14, 30), 30, StatutsRendezVous.Propose),
        new("Villa 4 façades à Spa (démo)", EmailClient2, 5, new TimeOnly(11, 0), 30, StatutsRendezVous.Propose),
        new("Villa de prestige au bord de l’eau à Liège (démo)", EmailClient1, 2, new TimeOnly(10, 0), 45, StatutsRendezVous.Accepte),
        new("Maison mitoyenne à Seraing (démo)", EmailClient2, 4, new TimeOnly(15, 30), 30, StatutsRendezVous.Accepte),
        new("Appartement 2 chambres à Liège-Centre (démo)", EmailClient2, -10, new TimeOnly(16, 0), 30, StatutsRendezVous.Accepte),
        new("Commerce à louer à Charleroi (démo)", EmailClient1, -2, new TimeOnly(9, 30), 45, StatutsRendezVous.Annule),
    ];

    public static async Task SeedDemoRendezVousAsync(ApplicationDbContext db)
    {
        var agentDemo = await db.Utilisateurs
            .Where(u => u.IdentityUser.Email == IdentitySeeder.EmailAgentDemo)
            .Select(u => new { u.Id, u.AgenceId })
            .SingleOrDefaultAsync();

        if (agentDemo?.AgenceId is null)
        {
            return;
        }

        // Ne rien recréer si l'agence possède déjà des rendez-vous (évite les doublons).
        bool dejaPresent = await db.RendezVous
            .AnyAsync(r => r.Bien != null && r.Bien.Annonceur.AgenceId == agentDemo.AgenceId);
        if (dejaPresent)
        {
            return;
        }

        var clients = await db.Utilisateurs
            .Where(u => u.IdentityUser.Email == EmailClient1 || u.IdentityUser.Email == EmailClient2)
            .Select(u => new { u.Id, Email = u.IdentityUser.Email! })
            .ToDictionaryAsync(u => u.Email);

        string[] titres = RendezVousInitiaux.Select(r => r.TitreBien).Distinct().ToArray();
        var biens = await db.Biens
            .Where(b => b.Titre != null && titres.Contains(b.Titre))
            .Select(b => new { b.Id, Titre = b.Titre! })
            .ToDictionaryAsync(b => b.Titre);

        var statutsRdv = await db.StatutsRendezVous.ToDictionaryAsync(s => s.Libelle, s => s.Id);
        var statutReserveId = await db.StatutsDisponibilite
            .Where(s => s.Libelle == StatutsDisponibilite.Reserve)
            .Select(s => (int?)s.Id)
            .SingleOrDefaultAsync();

        if (statutReserveId is null)
        {
            return;
        }

        var fuseauBelge = TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels");
        var aujourdHuiBelge = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, fuseauBelge));

        foreach (var demo in RendezVousInitiaux)
        {
            if (!clients.TryGetValue(demo.EmailClient, out var client)
                || !biens.TryGetValue(demo.TitreBien, out var bien)
                || !statutsRdv.TryGetValue(demo.Statut, out var statutId))
            {
                continue;
            }

            var dateLocale = aujourdHuiBelge.AddDays(demo.DecalageJours);
            var dateHeureUtc = HorairesVisite.ConvertirEnUtc(dateLocale, demo.HeureLocale);
            if (dateHeureUtc is null)
            {
                continue;
            }

            // Créneau réservé lié : permet à PUT /api/rendez-vous/{id}/accepter ou /refuser de fonctionner.
            var disponibilite = new DisponibiliteEntity
            {
                BienId = bien.Id,
                StatutDisponibiliteId = statutReserveId.Value,
                Date = dateLocale,
                Heure = demo.HeureLocale,
                DureeMinutes = demo.DureeMinutes,
            };
            db.Disponibilites.Add(disponibilite);

            db.RendezVous.Add(new RendezVousEntity
            {
                BienId = bien.Id,
                ProposeParId = client.Id,
                Disponibilite = disponibilite,
                DateHeure = dateHeureUtc.Value,
                DureeMinutes = demo.DureeMinutes,
                StatutRendezVousId = statutId,
                AnnuleLeUtc = demo.Statut == StatutsRendezVous.Annule ? DateTime.UtcNow.AddDays(-3) : null,
            });
        }

        await db.SaveChangesAsync();
    }

    private sealed record RendezVousDemo(
        string TitreBien,
        string EmailClient,
        int DecalageJours,
        TimeOnly HeureLocale,
        int DureeMinutes,
        string Statut);
}
