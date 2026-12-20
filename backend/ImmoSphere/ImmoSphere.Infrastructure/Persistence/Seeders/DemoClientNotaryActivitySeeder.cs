using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence.Seeders;

/// <summary>
/// Alimente les écrans clients, propriétaire et notaires en développement uniquement (M5 / D9) :
/// notaires vérifiés complets (+ notaire en attente conservé), dossiers/associations notariales,
/// avis notaires avec réponse officielle, favoris clients et créneaux de visite propriétaire.
/// Entièrement idempotent.
/// </summary>
public static class DemoClientNotaryActivitySeeder
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        await EnrichVerifiedNotariesAsync(db);
        await SeedFavoritesAsync(db);
        await SeedNotaryAssociationsAsync(db);
        await SeedNotaryReviewsAsync(db);
        await SeedOwnerAvailabilitiesAsync(db);
    }

    private static async Task EnrichVerifiedNotariesAsync(ApplicationDbContext db)
    {
        var liegeProvince = await db.Provinces.FirstOrDefaultAsync(p => p.Libelle == "Liège");
        var hainautProvince = await db.Provinces.FirstOrDefaultAsync(p => p.Libelle == "Hainaut");

        await ConfigureNotaryAsync(
            db,
            "notaire.liege@example.test",
            liegeProvince?.Id,
            street: "Boulevard d'Avroy",
            number: "42",
            postalCode: "4000",
            city: "Liège",
            phone: "+32 4 221 30 40",
            bce: "0812345674",
            description: "Étude notariale spécialisée en droit immobilier, actes de vente, crédits hypothécaires et copropriétés en région liégeoise.",
            languages: ["fr", "en"]);

        await ConfigureNotaryAsync(
            db,
            "notaire.mons@example.test",
            hainautProvince?.Id ?? liegeProvince?.Id,
            street: "Rue de Nimy",
            number: "18",
            postalCode: "7000",
            city: "Mons",
            phone: "+32 65 31 44 20",
            bce: "0823456783",
            description: "Accompagnement complet des acheteurs et vendeurs dans le Hainaut : compromis, actes authentiques et successions.",
            languages: ["fr", "nl"]);

        await db.SaveChangesAsync();
    }

    private static async Task ConfigureNotaryAsync(
        ApplicationDbContext db,
        string email,
        int? provinceId,
        string street,
        string number,
        string postalCode,
        string city,
        string phone,
        string bce,
        string description,
        string[] languages)
    {
        var notary = await db.Notaries
            .Include(n => n.User).ThenInclude(u => u.IdentityUser)
            .Include(n => n.Languages)
            .FirstOrDefaultAsync(n => n.User.IdentityUser.Email == email);

        if (notary is null)
        {
            return;
        }

        notary.IsVerified = true;
        notary.ProvinceId ??= provinceId;
        notary.Street ??= street;
        notary.Number ??= number;
        notary.PostalCode ??= postalCode;
        notary.City ??= city;
        notary.Description ??= description;
        notary.User.Telephone ??= phone;
        notary.User.NotaryBceNumber ??= bce;

        foreach (string code in languages)
        {
            if (!notary.Languages.Any(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase)))
            {
                notary.Languages.Add(new NotaryLanguageEntity { NotaryId = notary.UserId, Code = code });
            }
        }
    }

    private static async Task SeedFavoritesAsync(ApplicationDbContext db)
    {
        var publishedIds = await db.Biens
            .AsNoTracking()
            .Where(b => b.StatutPublication == StatutAnnonce.Publiee)
            .OrderBy(b => b.Id)
            .Select(b => b.Id)
            .Take(5)
            .ToListAsync();

        if (publishedIds.Count == 0)
        {
            return;
        }

        await AddFavoritesForUserAsync(db, "client.demo@example.test", publishedIds.Take(3));
        await AddFavoritesForUserAsync(db, "john.doe@gmail.com", publishedIds.Skip(1).Take(2));
        await db.SaveChangesAsync();
    }

    private static async Task AddFavoritesForUserAsync(
        ApplicationDbContext db,
        string email,
        IEnumerable<int> bienIds)
    {
        int? userId = await db.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUser.Email == email)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync();

        if (userId is null)
        {
            return;
        }

        var existing = await db.Favoris
            .AsNoTracking()
            .Where(f => f.UtilisateurId == userId.Value)
            .Select(f => f.BienId)
            .ToHashSetAsync();

        foreach (int bienId in bienIds)
        {
            if (existing.Add(bienId))
            {
                db.Favoris.Add(new FavoriEntity
                {
                    UtilisateurId = userId.Value,
                    BienId = bienId,
                    DateAjoutUtc = DateTime.UtcNow.AddDays(-2),
                });
            }
        }
    }

    private static async Task SeedNotaryAssociationsAsync(ApplicationDbContext db)
    {
        var client = await FindUserByEmailAsync(db, "client.demo@example.test");
        var john = await FindUserByEmailAsync(db, "john.doe@gmail.com");
        var notaryLiege = await FindUserByEmailAsync(db, "notaire.liege@example.test");
        var notaryMons = await FindUserByEmailAsync(db, "notaire.mons@example.test");

        var publishedBienIds = await db.Biens
            .AsNoTracking()
            .Where(b => b.StatutPublication == StatutAnnonce.Publiee)
            .OrderBy(b => b.Id)
            .Select(b => b.Id)
            .Take(2)
            .ToListAsync();

        if (publishedBienIds.Count == 0)
        {
            return;
        }

        int firstBienId = publishedBienIds[0];

        if (client is not null && notaryLiege is not null)
        {
            await EnsureAssociationAsync(db, client.Id, notaryLiege.Id, firstBienId, NotaryAssociationStatuses.Accepted,
                "Dossier d'acquisition confirmé — prêt pour la signature de l'acte.");
        }

        if (john is not null && notaryLiege is not null)
        {
            await EnsureAssociationAsync(db, john.Id, notaryLiege.Id, firstBienId, NotaryAssociationStatuses.Pending,
                "Bonjour Maître, nous souhaiterions vous confier la relecture du compromis.");
        }

        // UX_association_notaire_active interdit deux associations actives (Pending/Accepted) pour un même couple (Utilisateur, Bien).
        if (publishedBienIds.Count >= 2 && john is not null && notaryMons is not null)
        {
            await EnsureAssociationAsync(db, john.Id, notaryMons.Id, publishedBienIds[1], NotaryAssociationStatuses.Accepted,
                "Dossier immobilier en cours d'instruction à Mons.");
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedNotaryReviewsAsync(ApplicationDbContext db)
    {
        var owner = await FindUserByEmailAsync(db, "proprietaire.demo@example.test");
        var john = await FindUserByEmailAsync(db, "john.doe@gmail.com");
        var notaryLiege = await FindUserByEmailAsync(db, "notaire.liege@example.test");
        var notaryMons = await FindUserByEmailAsync(db, "notaire.mons@example.test");

        if (owner is not null && notaryLiege is not null)
        {
            var review = await EnsureNotaryReviewAsync(
                db,
                owner.Id,
                notaryLiege.Id,
                5,
                "Explications très claires sur le compromis et suivi irréprochable jusqu'à l'acte authentique.");

            if (review is not null && !await db.ReponsesAvis.AnyAsync(r => r.AvisId == review.Id))
            {
                db.ReponsesAvis.Add(new ReponseAvisEntity
                {
                    AvisId = review.Id,
                    AuteurId = notaryLiege.Id,
                    Texte = "Merci beaucoup pour votre confiance. Ce fut un plaisir de vous accompagner dans votre projet.",
                    DatePublication = DateTime.UtcNow.AddDays(-3),
                });
                await db.SaveChangesAsync();
            }
        }

        if (john is not null && notaryMons is not null)
        {
            await EnsureNotaryReviewAsync(
                db,
                john.Id,
                notaryMons.Id,
                4,
                "Étude réactive et disponible pour répondre à nos questions avant la signature.");
        }
    }

    private static async Task EnsureAssociationAsync(
        ApplicationDbContext db,
        int userId,
        int notaryUserId,
        int bienId,
        int statusId,
        string message)
    {
        bool isActiveStatus = statusId is NotaryAssociationStatuses.Pending or NotaryAssociationStatuses.Accepted;

        if (isActiveStatus)
        {
            bool hasActiveInLocal = db.NotaryAssociations.Local.Any(a =>
                a.UtilisateurId == userId
                && a.BienId == bienId
                && (a.StatusId == NotaryAssociationStatuses.Pending || a.StatusId == NotaryAssociationStatuses.Accepted));

            if (hasActiveInLocal || await db.NotaryAssociations.AsNoTracking().AnyAsync(a =>
                    a.UtilisateurId == userId
                    && a.BienId == bienId
                    && (a.StatusId == NotaryAssociationStatuses.Pending || a.StatusId == NotaryAssociationStatuses.Accepted)))
            {
                return;
            }
        }

        bool sameExists = db.NotaryAssociations.Local.Any(a =>
                a.UtilisateurId == userId && a.NotaryId == notaryUserId && a.BienId == bienId)
            || await db.NotaryAssociations.AsNoTracking().AnyAsync(a =>
                a.UtilisateurId == userId && a.NotaryId == notaryUserId && a.BienId == bienId);

        if (sameExists)
        {
            return;
        }

        if (!await db.Notaries.AsNoTracking().AnyAsync(n => n.UserId == notaryUserId)
            || !await db.NotaryAssociationStatuses.AsNoTracking().AnyAsync(s => s.Id == statusId))
        {
            return;
        }

        db.NotaryAssociations.Add(new NotaryAssociationEntity
        {
            Id = Guid.NewGuid(),
            UtilisateurId = userId,
            NotaryId = notaryUserId,
            BienId = bienId,
            StatusId = statusId,
            Message = message,
            SubmittedAtUtc = DateTime.UtcNow.AddDays(-6),
        });
    }

    private static async Task<AvisEntity?> EnsureNotaryReviewAsync(
        ApplicationDbContext db,
        int authorUserId,
        int notaryUserId,
        int rating,
        string comment)
    {
        if (!await db.Notaries.AsNoTracking().AnyAsync(n => n.UserId == notaryUserId))
        {
            return null;
        }

        var existing = await db.Avis
            .FirstOrDefaultAsync(a => a.AuteurId == authorUserId && a.UtilisateurEvalueId == notaryUserId);

        if (existing is not null)
        {
            return existing;
        }

        var created = new AvisEntity
        {
            AuteurId = authorUserId,
            UtilisateurEvalueId = notaryUserId,
            NbEtoiles = rating,
            Libelle = comment,
            DatePublication = DateTime.UtcNow.AddDays(-5),
        };
        db.Avis.Add(created);
        await db.SaveChangesAsync();
        return created;
    }

    private static async Task SeedOwnerAvailabilitiesAsync(ApplicationDbContext db)
    {
        var owner = await FindUserByEmailAsync(db, "proprietaire.demo@example.test");
        if (owner is null)
        {
            return;
        }

        var ownerBienId = await db.Biens
            .AsNoTracking()
            .Where(b => b.AnnonceurId == owner.Id && b.StatutPublication == StatutAnnonce.Publiee)
            .OrderBy(b => b.Id)
            .Select(b => (int?)b.Id)
            .FirstOrDefaultAsync();

        var freeStatus = await db.StatutsDisponibilite
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Libelle == StatutsDisponibilite.Libre);

        if (ownerBienId is null || freeStatus is null)
        {
            return;
        }

        if (!await db.Disponibilites.AnyAsync(d => d.BienId == ownerBienId.Value))
        {
            var slotDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));
            db.Disponibilites.Add(new DisponibiliteEntity
            {
                BienId = ownerBienId.Value,
                Date = slotDate,
                Heure = new TimeOnly(14, 0),
                DureeMinutes = 30,
                StatutDisponibiliteId = freeStatus.Id,
            });
            await db.SaveChangesAsync();
        }
    }

    private static Task<UtilisateurEntity?> FindUserByEmailAsync(ApplicationDbContext db, string email) =>
        db.Utilisateurs
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.IdentityUser.Email == email);
}
