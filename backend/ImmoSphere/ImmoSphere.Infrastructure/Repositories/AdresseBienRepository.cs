using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Connectivity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public sealed class AdresseBienRepository(ApplicationDbContext db)
{
    public Task<BienEntity?> TrouverBienAsync(string identityUserId, int id, CancellationToken token) =>
        DroitsBienQuery.BiensGerables(db, identityUserId)
            .Include(b => b.EtatVente)
            .SingleOrDefaultAsync(b => b.Id == id
                && b.StatutPublication != StatutAnnonce.RetireeParModeration, token);

    public async Task<bool> EnregistrerAsync(BienEntity bien, AdresseBelgeBest adresse, CancellationToken token)
    {
        var point = adresse.Coordonnees
            ?? throw new ArgumentException("L’adresse confirmée doit contenir ses coordonnées.", nameof(adresse));
        // Sérialise le changement d’adresse avec l’enregistrement de la couverture Internet.
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(token) : null;
        if (transaction is not null)
        {
            var adresseActuelle = (await db.Biens.FromSqlInterpolated($"SELECT * FROM bien WHERE id_bien = {bien.Id} FOR UPDATE")
                .AsNoTracking().ToListAsync(token)).SingleOrDefault();
            if (adresseActuelle is null || adresseActuelle.AnnonceurId != bien.AnnonceurId
                || adresseActuelle.StatutPublication == StatutAnnonce.RetireeParModeration
                || await EstVenduAsync(adresseActuelle.EtatVenteId, token))
                throw new DbUpdateConcurrencyException("Le bien n’est plus modifiable.");

            var entreeActuelle = db.Entry(bien);
            entreeActuelle.CurrentValues.SetValues(adresseActuelle);
            entreeActuelle.OriginalValues.SetValues(adresseActuelle);
        }

        bool adresseModifiee = (bien.Rue, bien.Numero, bien.Boite, bien.CodePostal, bien.Localite)
            != (adresse.Rue, adresse.Numero, adresse.Boite, adresse.CodePostal, adresse.Localite)
            || (bien.IdentifiantAdresseBest, bien.AdresseLatitude, bien.AdresseLongitude)
                != (adresse.IdentifiantBest, (double?)point.Latitude, (double?)point.Longitude);

        bien.Rue = adresse.Rue;
        bien.Numero = adresse.Numero;
        bien.Boite = adresse.Boite;
        bien.CodePostal = adresse.CodePostal;
        bien.Localite = adresse.Localite;
        bien.IdentifiantAdresseBest = adresse.IdentifiantBest;
        bien.CodeInsCommune = ReferentielCommunes.TrouverCodeIns(adresse);
        bien.AdresseLatitude = point.Latitude;
        bien.AdresseLongitude = point.Longitude;
        var entree = db.Entry(bien);
        entree.Property(b => b.Rue).IsModified = true;
        entree.Property(b => b.Numero).IsModified = true;
        entree.Property(b => b.Boite).IsModified = true;
        entree.Property(b => b.CodePostal).IsModified = true;
        entree.Property(b => b.Localite).IsModified = true;
        entree.Property(b => b.IdentifiantAdresseBest).IsModified = true;
        entree.Property(b => b.CodeInsCommune).IsModified = true;
        entree.Property(b => b.AdresseLatitude).IsModified = true;
        entree.Property(b => b.AdresseLongitude).IsModified = true;

        if (adresseModifiee && transaction is null)
            db.CouverturesInternetBiens.RemoveRange(await db.CouverturesInternetBiens.Where(c => c.BienId == bien.Id).ToListAsync(token));

        await db.SaveChangesAsync(token);
        if (transaction is not null)
        {
            if (adresseModifiee)
                await db.CouverturesInternetBiens.Where(c => c.BienId == bien.Id).ExecuteDeleteAsync(token);
            await transaction.CommitAsync(token);
        }

        return adresseModifiee && bien.StatutPublication == StatutAnnonce.Publiee;
    }

    private Task<bool> EstVenduAsync(int? etatVenteId, CancellationToken token) =>
        etatVenteId is int id
            ? db.EtatsVente.AsNoTracking().AnyAsync(e => e.Id == id && e.Libelle == EtatsCommerciauxBien.Vendu, token)
            : Task.FromResult(false);
}
