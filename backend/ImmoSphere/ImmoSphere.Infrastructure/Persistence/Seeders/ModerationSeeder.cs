using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence.Seeders;

/// <summary>
/// Données de démonstration pour les écrans de modération (UC 32, 33, 34), en Development uniquement.
/// Idempotent : ne duplique rien et ne suspend aucun compte de démo principal.
/// </summary>
public static class ModerationSeeder
{
    public static async Task SeedDemoModerationAsync(ApplicationDbContext db)
    {
        await SeedDatesInscriptionAsync(db);
        await SeedSignalementsUtilisateursAsync(db);
        await SeedSignalementsBiensAsync(db);
        await SeedSignalementsAvisAsync(db);
    }

    private static async Task SeedDatesInscriptionAsync(ApplicationDbContext db)
    {
        var utilisateurs = await db.Utilisateurs.Where(u => u.DateInscription == null).OrderBy(u => u.Id).ToListAsync();
        if (utilisateurs.Count == 0) return;

        var baseDate = new DateTime(2026, 5, 10, 9, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < utilisateurs.Count; i++)
        {
            utilisateurs[i].DateInscription = baseDate.AddDays(i * 12);
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedSignalementsUtilisateursAsync(ApplicationDbContext db)
    {
        if (await db.SignalementsUtilisateurs.AnyAsync()) return;

        var profils = await db.Utilisateurs
            .Select(u => new { u.Id, u.IdentityUser.Email })
            .ToDictionaryAsync(u => u.Email ?? string.Empty, u => u.Id);

        if (!profils.TryGetValue("client.demo@example.test", out int clientId)
            || !profils.TryGetValue("agent.demo@example.test", out int agentId)
            || !profils.TryGetValue("proprietaire.demo@example.test", out int proprioId))
        {
            return;
        }

        var items = new List<SignalementUtilisateurEntity>
        {
            new()
            {
                UtilisateurSignaleId = clientId,
                AuteurId = agentId,
                Motif = "INAPPROPRIATE_BEHAVIOR",
                Commentaire = "Rendez-vous annulés à répétition sans prévenir l'agence.",
                DateSignalement = new DateTime(2026, 10, 18, 11, 20, 0, DateTimeKind.Utc),
                Statut = ReglesModerationAdmin.StatutSignalementEnAttente,
            },
            new()
            {
                UtilisateurSignaleId = clientId,
                AuteurId = proprioId,
                Motif = "SPAM",
                Commentaire = "Messages répétés et sollicitations hors sujet envoyés via la plateforme.",
                DateSignalement = new DateTime(2026, 10, 19, 14, 15, 0, DateTimeKind.Utc),
                Statut = ReglesModerationAdmin.StatutSignalementEnAttente,
            },
        };

        if (profils.TryGetValue("agent2.demo@example.test", out int agent2Id))
        {
            items.Add(new SignalementUtilisateurEntity
            {
                UtilisateurSignaleId = agent2Id,
                AuteurId = clientId,
                Motif = "MISLEADING_INFORMATION",
                Commentaire = "Informations inexactes communiquées lors d'une visite.",
                DateSignalement = new DateTime(2026, 10, 17, 9, 45, 0, DateTimeKind.Utc),
                Statut = ReglesModerationAdmin.StatutSignalementEnAttente,
            });
        }

        db.SignalementsUtilisateurs.AddRange(items);
        await db.SaveChangesAsync();
    }

    private static async Task SeedSignalementsBiensAsync(ApplicationDbContext db)
    {
        if (await db.SignalementsBiens.AnyAsync()) return;

        var biensPublies = await db.Biens
            .Where(b => b.StatutPublication == StatutAnnonce.Publiee)
            .OrderBy(b => b.Id)
            .Take(3)
            .Select(b => b.Id)
            .ToListAsync();

        var auteurs = await db.Utilisateurs
            .Where(u => u.IdentityUser.Email == "client.demo@example.test" || u.IdentityUser.Email == "john.doe@gmail.com")
            .Select(u => u.Id)
            .ToListAsync();

        if (biensPublies.Count == 0 || auteurs.Count == 0) return;

        var items = new List<SignalementBienEntity>
        {
            new()
            {
                BienId = biensPublies[0],
                AuteurId = auteurs[0],
                Motif = "MISLEADING_CONTENT",
                Commentaire = "La surface habitable annoncée ne correspond pas aux plans présentés lors de la visite.",
                DateSignalement = new DateTime(2026, 10, 19, 10, 30, 0, DateTimeKind.Utc),
                Statut = ReglesModerationAdmin.StatutSignalementEnAttente,
            },
            new()
            {
                BienId = biensPublies[0],
                AuteurId = auteurs.Count > 1 ? auteurs[1] : auteurs[0],
                Motif = "MISLEADING_CONTENT",
                Commentaire = "Photos ne correspondant pas au bien réellement mis en vente.",
                DateSignalement = new DateTime(2026, 10, 19, 14, 15, 0, DateTimeKind.Utc),
                Statut = ReglesModerationAdmin.StatutSignalementEnAttente,
            },
        };

        if (biensPublies.Count > 1)
        {
            items.Add(new SignalementBienEntity
            {
                BienId = biensPublies[1],
                AuteurId = auteurs[0],
                Motif = "SUSPICIOUS_INFORMATION",
                Commentaire = "Certificat PEB annoncé incohérent avec l'année de construction.",
                DateSignalement = new DateTime(2026, 10, 18, 17, 40, 0, DateTimeKind.Utc),
                Statut = ReglesModerationAdmin.StatutSignalementEnAttente,
            });
        }

        if (biensPublies.Count > 2)
        {
            items.Add(new SignalementBienEntity
            {
                BienId = biensPublies[2],
                AuteurId = auteurs.Count > 1 ? auteurs[1] : auteurs[0],
                Motif = "INAPPROPRIATE_PHOTOS",
                Commentaire = "Photographies floues contenant des informations personnelles visibles.",
                DateSignalement = new DateTime(2026, 10, 18, 11, 20, 0, DateTimeKind.Utc),
                Statut = ReglesModerationAdmin.StatutSignalementEnAttente,
            });
        }

        db.SignalementsBiens.AddRange(items);
        await db.SaveChangesAsync();
    }

    private static async Task SeedSignalementsAvisAsync(ApplicationDbContext db)
    {
        if (await db.SignalementsAvis.AnyAsync()) return;

        var avis = await db.Avis
            .Where(a => a.NbEtoiles != null)
            .OrderBy(a => a.NbEtoiles)
            .ThenByDescending(a => a.DatePublication)
            .Take(2)
            .Select(a => new { a.Id, a.AuteurId })
            .ToListAsync();

        var rapporteurs = await db.Utilisateurs
            .Where(u => u.IdentityUser.Email == "agent.demo@example.test"
                || u.IdentityUser.Email == "agent2.demo@example.test"
                || u.IdentityUser.Email == "client.demo@example.test")
            .Select(u => u.Id)
            .ToListAsync();

        if (avis.Count == 0 || rapporteurs.Count < 2) return;

        var items = new List<SignalementAvisEntity>();
        var candidats0 = rapporteurs.Where(id => id != avis[0].AuteurId).Take(2).ToList();
        if (candidats0.Count >= 1)
        {
            items.Add(new SignalementAvisEntity
            {
                AvisId = avis[0].Id,
                AuteurId = candidats0[0],
                Motif = ReferentielSignalementAvis.MotifFaussesInformations,
                Commentaire = "Le commentaire évoque un prix différent du mandat officiel.",
                DateSignalement = new DateTime(2026, 10, 18, 14, 20, 0, DateTimeKind.Utc),
                Statut = ReferentielSignalementAvis.StatutEnAttente,
            });
        }

        if (candidats0.Count >= 2)
        {
            items.Add(new SignalementAvisEntity
            {
                AvisId = avis[0].Id,
                AuteurId = candidats0[1],
                Motif = ReferentielSignalementAvis.MotifProposInappropries,
                Commentaire = "Propos jugés diffamatoires envers le conseiller.",
                DateSignalement = new DateTime(2026, 10, 19, 9, 10, 0, DateTimeKind.Utc),
                Statut = ReferentielSignalementAvis.StatutEnAttente,
            });
        }

        if (avis.Count > 1)
        {
            var rapporteur1 = rapporteurs.FirstOrDefault(id => id != avis[1].AuteurId);
            if (rapporteur1 != 0)
            {
                items.Add(new SignalementAvisEntity
                {
                    AvisId = avis[1].Id,
                    AuteurId = rapporteur1,
                    Motif = ReferentielSignalementAvis.MotifHorsSujet,
                    Commentaire = "Commentaire sans lien direct avec la prestation évaluée.",
                    DateSignalement = new DateTime(2026, 10, 17, 16, 5, 0, DateTimeKind.Utc),
                    Statut = ReferentielSignalementAvis.StatutEnAttente,
                });
            }
        }

        if (items.Count > 0)
        {
            db.SignalementsAvis.AddRange(items);
            await db.SaveChangesAsync();
        }
    }
}
