using System.Linq.Expressions;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Connectivity;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public partial class BienRepository
{
    private const int SimilarLimit = 4;
    private const double NearbyDistanceKm = 20;
    private const double MaximumDistanceKm = 50;
    private const double PreferredPriceDifference = 0.25;
    private const double MaximumPriceDifference = 0.50;

    public async Task<IReadOnlyList<BienRechercheResume>> GetSimilarAsync(
        int id, CancellationToken cancellationToken, bool sameTransactionOnly = false, int? page = null)
    {
        var published = _context.Biens.AsNoTracking()
            .Where(b => b.StatutPublication == StatutAnnonce.Publiee);
        var reference = await published.Where(b => b.Id == id)
            .Select(ToComparison).SingleOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException();
        int offset = (int)Math.Min(int.MaxValue, (Math.Max(1L, page ?? 1) - 1) * SimilarLimit);
        int limit = page.HasValue ? SimilarLimit + 1 : SimilarLimit;

        var sameTransaction = published.Where(b => b.Id != id
            && b.TypeTransactionId == reference.TransactionId
            && (b.EtatVente == null || b.EtatVente.Libelle.Trim() == EtatsCommerciauxBien.Disponible
                || b.EtatVente.Libelle.Trim() == "À vendre" || b.EtatVente.Libelle.Trim() == "À louer"));

        if (sameTransactionOnly)
        {
            return await sameTransaction.OrderByDescending(b => b.DatePublication)
                .ThenByDescending(b => b.Id)
                .Skip(offset)
                .Take(limit)
                .Select(ToSearchResume)
                .ToListAsync(cancellationToken);
        }

        var candidates = sameTransaction.Where(b => b.TypeBienId == reference.TypeId);
        PositionBien? referencePosition = reference.PublicPosition();
        var ranked = (await candidates.Select(ToComparison).ToListAsync(cancellationToken))
            .Select(candidate => Rank(reference, referencePosition, candidate))
            .OfType<SimilarRank>()
            .OrderBy(rank => rank.Tier)
            .ThenByDescending(rank => rank.Score)
            .ThenByDescending(rank => rank.Id)
            .Skip(offset)
            .Take(limit)
            .Select(rank => rank.Id)
            .ToArray();

        if (ranked.Length == 0) return [];

        var summaries = await candidates.Where(b => ranked.Contains(b.Id))
            .Select(ToSearchResume).ToDictionaryAsync(b => b.Id, cancellationToken);
        return ranked.Where(summaries.ContainsKey).Select(id => summaries[id]).ToArray();
    }

    private static SimilarRank? Rank(Comparison reference, PositionBien? origin, Comparison candidate)
    {
        var destination = candidate.PublicPosition();
        double? distance = SameMunicipality(reference, candidate)
            ? 0
            : origin is not null && destination is not null ? DistanceKm(origin, destination) : null;
        double? priceDifference = RelativeDifference(reference.Price, candidate.Price);

        // Aucune suggestion sans au moins un rapprochement sur le prix ou la localisation.
        if (distance > MaximumDistanceKm || priceDifference > MaximumPriceDifference
            || (distance is null && priceDifference is null))
        {
            return null;
        }

        int tier = (distance, priceDifference) switch
        {
            (null, _) or (_, null) => 3,
            (<= NearbyDistanceKm, <= PreferredPriceDifference) => 0,
            (_, <= PreferredPriceDifference) => 1,
            _ => 2
        };

        bool land = reference.TypeName == "Terrain";
        bool residential = !land && reference.TypeName != "Commerce / Bureau";
        double? surface = land
            ? RelativeDifference(reference.LandArea, candidate.LandArea)
            : RelativeDifference(reference.LivingArea, candidate.LivingArea);
        int? bedrooms = residential && reference.Bedrooms is int first && candidate.Bedrooms is int second
            ? Math.Abs(first - second)
            : null;

        var criteria = new (int Weight, double? Similarity)[]
        {
            (40, distance is double km ? 1 - km / MaximumDistanceKm : null),
            (35, priceDifference is double price ? 1 - price / MaximumPriceDifference : null),
            (15, surface is double difference ? Math.Max(0, 1 - difference) : null),
            (10, bedrooms is int gap ? Math.Max(0, 1 - gap / 3.0) : null)
        };
        var known = criteria.Where(criterion => criterion.Similarity.HasValue).ToArray();
        double score = known.Sum(criterion => criterion.Weight * criterion.Similarity!.Value)
            / known.Sum(criterion => criterion.Weight);
        return new SimilarRank(candidate.Id, tier, score);
    }

    private static double? RelativeDifference(decimal? origin, decimal? candidate) =>
        origin > 0 && candidate > 0
            ? Math.Abs((double)candidate.Value - (double)origin.Value) / (double)origin.Value
            : null;

    private static bool SameMunicipality(Comparison origin, Comparison candidate) =>
        !string.IsNullOrWhiteSpace(origin.MunicipalityCode) && !string.IsNullOrWhiteSpace(candidate.MunicipalityCode)
            ? origin.MunicipalityCode == candidate.MunicipalityCode
            : !string.IsNullOrWhiteSpace(origin.PostalCode) && origin.PostalCode == candidate.PostalCode
                && !string.IsNullOrWhiteSpace(origin.City)
                && string.Equals(origin.City.Trim(), candidate.City?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static double DistanceKm(PositionBien first, PositionBien second)
    {
        const double radians = Math.PI / 180;
        double deltaLatitude = (second.Latitude - first.Latitude) * radians;
        double deltaLongitude = (second.Longitude - first.Longitude) * radians;
        double haversine = Math.Pow(Math.Sin(deltaLatitude / 2), 2)
            + Math.Cos(first.Latitude * radians) * Math.Cos(second.Latitude * radians)
            * Math.Pow(Math.Sin(deltaLongitude / 2), 2);
        return 2 * 6371 * Math.Asin(Math.Sqrt(Math.Clamp(haversine, 0, 1)));
    }

    private static readonly Expression<Func<BienEntity, Comparison>> ToComparison =
        b => new Comparison(b.Id, b.TypeBienId, b.TypeTransactionId, b.TypeBien.Libelle,
            b.Prix, b.SurfaceHab, b.SurfaceTerrain, b.NbChambres, b.CodeInsCommune, b.Localite, b.CodePostal,
            b.EstAdresseConfidentielle == true ? null : b.AdresseLatitude,
            b.EstAdresseConfidentielle == true ? null : b.AdresseLongitude);

    private sealed record Comparison(int Id, int TypeId, int TransactionId, string TypeName,
        decimal? Price, decimal? LivingArea, decimal? LandArea, int? Bedrooms,
        string? MunicipalityCode, string? City, string? PostalCode, double? Latitude, double? Longitude)
    {
        public PositionBien? PublicPosition() => PositionBien.DepuisCoordonnees(Latitude, Longitude)
            ?? ReferentielCommunes.TrouverPosition(MunicipalityCode, City, PostalCode)
            ?? ReferentielCommunes.TrouverRepere(City, PostalCode);
    }

    private sealed record SimilarRank(int Id, int Tier, double Score);
}
