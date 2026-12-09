using System.Globalization;
using System.Text.RegularExpressions;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Connectivity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public interface IBienCouvertureInternetRepository
{
    Task<bool> EnregistrerAsync(
        string identityUserId, BrouillonBienDetail brouillon, IReadOnlyList<FixedInternetCoverage> couverture,
        DateTimeOffset verifieLeUtc, CancellationToken cancellationToken);
}

public sealed partial class BienCouvertureInternetRepository(ApplicationDbContext context)
    : IBienCouvertureInternetRepository
{
    public Task<bool> EnregistrerAsync(
        string identityUserId, BrouillonBienDetail brouillon, IReadOnlyList<FixedInternetCoverage> couverture,
        DateTimeOffset verifieLeUtc, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(identityUserId);
        return EnregistrerAsync(
            new AdresseCouvertureBien(brouillon.Id, brouillon.Rue, brouillon.Numero, brouillon.Boite,
                brouillon.CodePostal, brouillon.Localite, brouillon.IdentifiantAdresseBest,
                brouillon.AdresseLatitude, brouillon.AdresseLongitude),
            identityUserId, couverture, verifieLeUtc, cancellationToken);
    }

    internal IQueryable<AdresseCouvertureBien> AnnoncesACompleter(int apresId) => context.Biens
        .AsNoTracking()
        .Where(b => b.Id > apresId && b.StatutPublication == StatutAnnonce.Publiee
            && !b.CouverturesInternet.Any())
        .OrderBy(b => b.Id)
        .Select(b => new AdresseCouvertureBien(b.Id, b.Rue, b.Numero, b.Boite, b.CodePostal, b.Localite,
            b.IdentifiantAdresseBest, b.AdresseLatitude, b.AdresseLongitude));

    internal Task<bool> CompleterAnnoncePublieeAsync(
        AdresseCouvertureBien adresse, IReadOnlyList<FixedInternetCoverage> couverture,
        DateTimeOffset verifieLeUtc, CancellationToken cancellationToken) => EnregistrerAsync(
            adresse, null, couverture, verifieLeUtc, cancellationToken);

    private async Task<bool> EnregistrerAsync(
        AdresseCouvertureBien adresse, string? identityUserId,
        IReadOnlyList<FixedInternetCoverage> couverture, DateTimeOffset verifieLeUtc,
        CancellationToken cancellationToken)
    {
        bool relationnel = context.Database.IsRelational();
        await using var transaction = relationnel
            ? await context.Database.BeginTransactionAsync(cancellationToken)
            : null;

        // L’enregistrement et la modification de l’adresse sont sérialisés sur la même ligne du bien.
        IQueryable<BienEntity> requete = relationnel
            ? context.Biens.FromSqlInterpolated($"""
                SELECT * FROM bien WHERE id_bien = {adresse.Id} FOR UPDATE
                """)
            : context.Biens.Where(b => b.Id == adresse.Id);
        BienEntity? bien = (await requete.AsNoTracking().ToListAsync(cancellationToken)).SingleOrDefault();
        StatutAnnonce statutAttendu = identityUserId is null ? StatutAnnonce.Publiee : StatutAnnonce.Brouillon;
        if (bien is null || bien.StatutPublication != statutAttendu
            || (bien.Rue, bien.Numero, bien.Boite, bien.CodePostal, bien.Localite)
                != (adresse.Rue, adresse.Numero, adresse.Boite, adresse.CodePostal, adresse.Localite)
            || (bien.IdentifiantAdresseBest, bien.AdresseLatitude, bien.AdresseLongitude)
                != (adresse.IdentifiantBest, adresse.Latitude, adresse.Longitude)
            || (identityUserId is not null && !await context.Utilisateurs.AnyAsync(
                u => u.Id == bien.AnnonceurId && u.IdentityUserId == identityUserId, cancellationToken)))
        {
            return false;
        }

        Dictionary<string, BienCouvertureInternetEntity> existants = await context.CouverturesInternetBiens
            .Where(c => c.BienId == bien.Id).ToDictionaryAsync(c => c.Operateur, cancellationToken);
        if (bien.StatutPublication == StatutAnnonce.Publiee ? existants.Count > 0
            : existants.Values.Any(c => c.VerifieLeUtc > verifieLeUtc))
        {
            return false;
        }

        Dictionary<string, FixedInternetCoverage> reseaux = couverture.ToDictionary(c => c.OperatorCode);
        foreach (var operateur in IbptFixedInternetClient.Operators)
        {
            reseaux.TryGetValue(operateur.Code, out FixedInternetCoverage? reseau);
            string statut = reseau is null ? "aucun_resultat" : BienCouvertureInternetEntity.StatutCouvertureDetectee;
            if (!existants.TryGetValue(operateur.Code, out BienCouvertureInternetEntity? resultat))
            {
                resultat = new BienCouvertureInternetEntity
                {
                    BienId = bien.Id,
                    Operateur = operateur.Code,
                    Statut = statut
                };
                context.CouverturesInternetBiens.Add(resultat);
            }

            resultat.Statut = statut;
            resultat.TypeReseau = reseau?.Network;
            resultat.Technologie = reseau?.Technology;
            (resultat.DescendantMinMbps, resultat.DescendantMaxMbps) = LireBornesMbps(reseau?.DownloadRange);
            (resultat.MontantMinMbps, resultat.MontantMaxMbps) = LireBornesMbps(reseau?.UploadRange);
            resultat.VerifieLeUtc = verifieLeUtc;
        }

        await context.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static (decimal? Min, decimal? Max) LireBornesMbps(string? valeur)
    {
        if (valeur is null) return (null, null);

        Match match = PlageMbps().Match(valeur);
        if (!match.Success) return (null, null);

        decimal min = decimal.Parse(match.Groups["min"].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
        if (match.Groups["ouverte"].Success) return (min, null);
        if (!match.Groups["max"].Success) return (min, min);

        decimal max = decimal.Parse(match.Groups["max"].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
        return min <= max ? (min, max) : (null, null);
    }

    [GeneratedRegex(@"^\s*(?<min>[0-9]{1,9}(?:[.,][0-9]{1,3})?)(?:\s*[-–]\s*(?<max>[0-9]{1,9}(?:[.,][0-9]{1,3})?)|\s*(?<ouverte>\+))?\s*(?:Mbps|Mbit/s)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PlageMbps();
}

internal sealed record AdresseCouvertureBien(
    int Id, string? Rue, string? Numero, string? Boite, string? CodePostal, string? Localite,
    string? IdentifiantBest, double? Latitude, double? Longitude);
