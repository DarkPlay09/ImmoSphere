using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Core.Bien;

/// <summary>Calcule la classe énergétique résidentielle selon la région belge du bien.</summary>
public static class ClassePerformanceEnergetique
{
    public static string? Calculer(
        string? region,
        double? consommation,
        string? classeEnregistree = null,
        string? codePostal = null)
    {
        string? regionNormalisee = NormaliserRegion(region, codePostal);
        string? fallback = string.IsNullOrWhiteSpace(classeEnregistree)
            ? null
            : classeEnregistree.Trim().ToUpperInvariant();

        if (regionNormalisee is null || consommation is not double valeur || !double.IsFinite(valeur))
            return fallback;

        string classe = regionNormalisee switch
        {
            "wallonia" => ClasseWallonne(valeur),
            "brussels" => ClasseBruxelloise(valeur),
            "flanders" => ClasseFlamande(valeur),
            _ => fallback ?? string.Empty
        };

        // Les anciennes données utilisent parfois 0 pour signifier « non renseigné ».
        return valeur == 0 && fallback is not null && !string.Equals(classe, fallback, StringComparison.OrdinalIgnoreCase)
            ? fallback
            : classe;
    }

    private static string? NormaliserRegion(string? region, string? codePostal)
    {
        string valeur = region?.Trim().ToLowerInvariant() ?? string.Empty;
        if (valeur is "wallonia" or "wallonie") return "wallonia";
        if (valeur is "brussels" or "bruxelles") return "brussels";
        if (valeur is "flanders" or "flandre") return "flanders";

        return RegionCodesPostaux.DepuisCodePostal(codePostal) switch
        {
            Region.Wallonie => "wallonia",
            Region.Bruxelles => "brussels",
            Region.Flandre => "flanders",
            _ => null
        };
    }

    private static string ClasseWallonne(double valeur) => valeur switch
    {
        <= 0 => "A++",
        <= 45 => "A+",
        <= 85 => "A",
        <= 170 => "B",
        <= 255 => "C",
        <= 340 => "D",
        <= 425 => "E",
        <= 510 => "F",
        _ => "G"
    };

    private static string ClasseBruxelloise(double valeur) => valeur switch
    {
        < 0 => "A++",
        <= 15 => "A+",
        <= 30 => "A",
        <= 45 => "A-",
        <= 62 => "B+",
        <= 78 => "B",
        <= 95 => "B-",
        <= 113 => "C+",
        <= 132 => "C",
        <= 150 => "C-",
        <= 170 => "D+",
        <= 190 => "D",
        <= 210 => "D-",
        <= 232 => "E+",
        <= 253 => "E",
        <= 275 => "E-",
        <= 345 => "F",
        _ => "G"
    };

    private static string ClasseFlamande(double valeur) => valeur switch
    {
        <= 0 => "A+",
        <= 100 => "A",
        <= 200 => "B",
        <= 300 => "C",
        <= 400 => "D",
        <= 500 => "E",
        _ => "F"
    };
}
