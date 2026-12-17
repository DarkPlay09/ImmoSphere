using System.Globalization;
using System.Text;
using System.Text.Json;
using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Infrastructure.Connectivity;

public static class ReferentielCommunes
{
    private static readonly Lazy<IndexCommunes> Index = new(Charger);

    public static string? TrouverCodeIns(AdresseBelgeBest adresse) =>
        TrouverCommune(adresse.Commune, adresse.CodePostal)?.CodeIns
        ?? TrouverCommune(adresse.Localite, adresse.CodePostal)?.CodeIns;

    public static PositionBien? TrouverPosition(string? codeIns, string? localite, string? codePostal)
    {
        var commune = TrouverCommuneParCodeIns(codeIns) ?? TrouverCommune(localite, codePostal);

        return commune is null ? null : new PositionBien(commune.Latitude, commune.Longitude);
    }

    public static string? TrouverRegion(string? codeIns, string? localite, string? codePostal) =>
        (TrouverCommuneParCodeIns(codeIns) ?? ResoudreCommune(localite, codePostal))?.Region;

    public static string? TrouverProvince(string? codeIns, string? localite, string? codePostal)
    {
        string? code = (TrouverCommuneParCodeIns(codeIns) ?? ResoudreCommune(localite, codePostal))?.CodeIns;
        if (code is null || code.Length < 2) return null;

        return code[..2] switch
        {
            "11" or "12" or "13" => "Anvers",
            "21" => "Bruxelles-Capitale",
            "23" or "24" => "Brabant flamand",
            "25" => "Brabant wallon",
            "31" or "32" or "33" or "34" or "35" or "36" or "37" or "38" => "Flandre-Occidentale",
            "41" or "42" or "43" or "44" or "45" or "46" => "Flandre-Orientale",
            "51" or "52" or "53" or "54" or "55" or "56" or "57" => "Hainaut",
            "61" or "62" or "63" or "64" => "Liège",
            "71" or "72" or "73" => "Limbourg",
            "81" or "82" or "83" or "84" or "85" => "Luxembourg",
            "91" or "92" or "93" => "Namur",
            _ => null
        };
    }

    private static Commune? TrouverCommuneParCodeIns(string? codeIns) =>
        codeIns is null ? null : Index.Value.ParCodeIns.GetValueOrDefault(codeIns);

    public static PositionBien? TrouverRepere(string? localite, string? codePostal)
    {
        var commune = ResoudreCommune(localite, codePostal);
        return commune is null ? null : new PositionBien(commune.Latitude, commune.Longitude);
    }

    private static Commune? ResoudreCommune(string? localite, string? codePostal)
    {
        var index = Index.Value;
        Commune? commune;
        if (!string.IsNullOrWhiteSpace(codePostal))
        {
            if (!index.ParCodePostal.TryGetValue(codePostal.Trim(), out var communes))
                return null;

            commune = string.IsNullOrWhiteSpace(localite)
                ? CorrespondanceUnique(communes)
                : TrouverCommune(localite, codePostal);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(localite))
                return null;

            var nom = Normaliser(localite);
            var communes = index.ParCodeIns.Values;
            var officielles = communes.Where(c => c.NomsOfficielsNormalises.Contains(nom)).Take(2).ToArray();
            commune = officielles.Length == 0
                ? CorrespondanceUnique(communes.Where(c => c.NomsNormalises.Contains(nom)))
                : CorrespondanceUnique(officielles);
        }

        return commune;
    }

    private static Commune? CorrespondanceUnique(IEnumerable<Commune> communes)
    {
        using var correspondances = communes.GetEnumerator();
        if (!correspondances.MoveNext())
            return null;

        var commune = correspondances.Current;
        return correspondances.MoveNext() ? null : commune;
    }

    private static Commune? TrouverCommune(string? localite, string? codePostal)
    {
        if (string.IsNullOrWhiteSpace(localite) || string.IsNullOrWhiteSpace(codePostal)
            || !Index.Value.ParCodePostal.TryGetValue(codePostal.Trim(), out var communes))
            return null;

        // BeSt peut renvoyer une section et sa commune dans le même libellé.
        var noms = localite.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Normaliser);
        return CorrespondanceUnique(communes.Where(commune => noms.Any(commune.NomsNormalises.Contains)));
    }

    private static string Normaliser(string nom) =>
        string.Concat(nom.Normalize(NormalizationForm.FormD)
            .Where(caractere => CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark))
            .Trim().ToUpperInvariant();

    private static IndexCommunes Charger()
    {
        using var fichier = typeof(ReferentielCommunes).Assembly.GetManifestResourceStream("communes-belges.json")
            ?? throw new InvalidOperationException("Le référentiel des communes belges est introuvable.");
        var communes = JsonSerializer.Deserialize<Commune[]>(fichier)
            ?? throw new InvalidOperationException("Le référentiel des communes belges est vide.");

        return new IndexCommunes(
            communes.ToDictionary(commune => commune.CodeIns),
            communes.SelectMany(commune => commune.CodesPostaux.Select(code => (Code: code, Commune: commune)))
                .GroupBy(entree => entree.Code)
                .ToDictionary(groupe => groupe.Key, groupe => groupe.Select(entree => entree.Commune).ToArray()));
    }

    private sealed record IndexCommunes(
        Dictionary<string, Commune> ParCodeIns, Dictionary<string, Commune[]> ParCodePostal);

    private sealed record Commune(
        string CodeIns, string[] Noms, double Latitude, double Longitude, string[] CodesPostaux, string[] Localites,
        string Region)
    {
        public HashSet<string> NomsOfficielsNormalises { get; } = Noms.Select(Normaliser).ToHashSet();
        public HashSet<string> NomsNormalises { get; } = Noms.Concat(Localites).Select(Normaliser).ToHashSet();
    }
}
