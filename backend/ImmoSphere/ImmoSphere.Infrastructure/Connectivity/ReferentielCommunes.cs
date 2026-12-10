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
