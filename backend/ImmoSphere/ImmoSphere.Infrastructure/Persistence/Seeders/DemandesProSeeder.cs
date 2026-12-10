using System.Text;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence.Seeders;

/// <summary>
/// Données de démonstration des demandes professionnelles (UC 39), en Development uniquement :
/// demandes de création d'agence (en attente, acceptée, refusée), une demande de vérification notaire
/// et leurs justificatifs (fichiers texte fictifs). Idempotent.
/// </summary>
public static class DemandesProSeeder
{
    private const string TypeContenuTexte = "text/plain";
    private const string EmailNotaireEnAttente = "notaire.namur@example.test";

    public static async Task SeedDemoDemandesProAsync(ApplicationDbContext db)
    {
        var profils = await db.Utilisateurs
            .Select(u => new { u.Id, u.IdentityUser.Email })
            .ToDictionaryAsync(u => u.Email ?? string.Empty, u => u.Id);

        await SeedDemandesAgenceAsync(db, profils);
        await SeedDemandeNotaireAsync(db, profils);
    }

    private static async Task SeedDemandesAgenceAsync(ApplicationDbContext db, IReadOnlyDictionary<string, int> profils)
    {
        if (await db.DemandesCreationAgence.AnyAsync()
            || !profils.TryGetValue("client.demo@example.test", out int clientId)
            || !profils.TryGetValue("proprietaire.demo@example.test", out int proprietaireId))
        {
            return;
        }

        var jardins = NouvelleDemande("Agence Les Jardins (démo)", "Liège", "4000", "0712.345.678", clientId, new DateTime(2026, 10, 18, 8, 42, 0, DateTimeKind.Utc));
        var ardennes = NouvelleDemande("Immo Ardennes Namur (démo)", "Jambes", "5100", "0723.456.789", proprietaireId, new DateTime(2026, 10, 16, 7, 10, 0, DateTimeKind.Utc));
        var meuse = NouvelleDemande("Meuse Habitat (démo)", "Huy", "4500", "0734.567.890", clientId, new DateTime(2026, 9, 28, 13, 5, 0, DateTimeKind.Utc));
        var condroz = NouvelleDemande("Condroz Immo (démo)", "Ciney", "5590", null, proprietaireId, new DateTime(2026, 9, 21, 9, 30, 0, DateTimeKind.Utc));
        db.DemandesCreationAgence.AddRange(jardins, ardennes, meuse, condroz);
        await db.SaveChangesAsync();

        foreach (var demande in new[] { jardins, ardennes, meuse, condroz })
        {
            AjouterJustificatif(db, ReglesDemandesPro.CodeTypeCreationAgence, demande.Id.ToString(),
                "extrait-bce.txt", $"Extrait BCE fictif de {demande.Nom} — document de démonstration.");
        }

        AjouterJustificatif(db, ReglesDemandesPro.CodeTypeCreationAgence, jardins.Id.ToString(),
            "agrement-ipi.txt", "Attestation d'agrément IPI fictive — document de démonstration.");

        db.DecisionsDemandesPro.AddRange(
            Decision(meuse, ReglesDemandesPro.StatutAcceptee, null, new DateTime(2026, 9, 30, 10, 0, 0, DateTimeKind.Utc)),
            Decision(condroz, ReglesDemandesPro.StatutRefusee, "Numéro d'entreprise absent et agrément IPI non fourni.",
                new DateTime(2026, 9, 24, 15, 20, 0, DateTimeKind.Utc)));
        await db.SaveChangesAsync();
    }

    /// <summary>Ouvre une demande de vérification pour un notaire de démo jamais traité.</summary>
    private static async Task SeedDemandeNotaireAsync(ApplicationDbContext db, IReadOnlyDictionary<string, int> profils)
    {
        if (!profils.TryGetValue(EmailNotaireEnAttente, out int notaireId)
            || await db.DecisionsDemandesPro.AnyAsync(d =>
                d.TypeDemande == ReglesDemandesPro.CodeTypeVerificationNotaire && d.DemandeurId == notaireId))
        {
            return;
        }

        var notaire = await db.Notaries.FirstOrDefaultAsync(n => n.UserId == notaireId);
        if (notaire is null || notaire.IsVerified || notaire.VerificationRequestId is not null)
        {
            return;
        }

        notaire.VerificationRequestId = Guid.NewGuid();
        notaire.City ??= "Namur";
        notaire.PostalCode ??= "5000";
        AjouterJustificatif(db, ReglesDemandesPro.CodeTypeVerificationNotaire, notaire.VerificationRequestId.Value.ToString(),
            "attestation-chambre-notaires.txt", "Attestation fictive de la Chambre des notaires — document de démonstration.");
        await db.SaveChangesAsync();
    }

    private static DemandeCreationAgenceEntity NouvelleDemande(
        string nom, string localite, string codePostal, string? bce, int demandeurId, DateTime dateDemande) => new()
    {
        Nom = nom,
        Description = $"Demande de création de l'agence {nom} sur ImmoSphere.",
        Localite = localite,
        CodePostal = codePostal,
        NumeroBce = bce,
        UtilisateurId = demandeurId,
        DateDemandeUtc = dateDemande,
    };

    private static DecisionDemandeProEntity Decision(
        DemandeCreationAgenceEntity demande, string statut, string? motif, DateTime dateDecision) => new()
    {
        TypeDemande = ReglesDemandesPro.CodeTypeCreationAgence,
        Reference = demande.Id.ToString(),
        DemandeurId = demande.UtilisateurId,
        EntiteNom = demande.Nom,
        Localite = demande.Localite,
        CodePostal = demande.CodePostal,
        DateDemandeUtc = demande.DateDemandeUtc,
        Statut = statut,
        Motif = motif,
        DateDecisionUtc = dateDecision,
    };

    private static void AjouterJustificatif(ApplicationDbContext db, string type, string reference, string nom, string texte)
    {
        byte[] contenu = Encoding.UTF8.GetBytes(texte);
        db.JustificatifsDemandesPro.Add(new JustificatifDemandeProEntity
        {
            TypeDemande = type,
            Reference = reference,
            NomFichier = nom,
            TypeContenu = TypeContenuTexte,
            Taille = contenu.Length,
            Contenu = contenu,
            DateDepotUtc = DateTime.UtcNow,
        });
    }
}
