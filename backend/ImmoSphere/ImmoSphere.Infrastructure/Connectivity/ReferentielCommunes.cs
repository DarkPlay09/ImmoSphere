using System.Globalization;
using System.Text;
using System.Text.Json;
using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Infrastructure.Connectivity;

internal static class ReferentielCommunes
{
    private static readonly Lazy<IndexCommunes> Index = new(Charger);

    public static string? TrouverCodeIns(AdresseBelgeBest adresse) =>
        TrouverCommune(adresse.Commune, adresse.CodePostal)?.CodeIns
        ?? TrouverCommune(adresse.Localite, adresse.CodePostal)?.CodeIns;

    public static PositionBien? TrouverPosition(string? codeIns, string? localite, string? codePostal)
    {
        var commune = codeIns is not null && Index.Value.ParCodeIns.TryGetValue(codeIns, out var correspondance)
            ? correspondance
            : TrouverCommune(localite, codePostal);

        return commune is null ? null : new PositionBien(commune.Latitude, commune.Longitude);
    }

    private static Commune? TrouverCommune(string? localite, string? codePostal)
    {
        if (string.IsNullOrWhiteSpace(localite) || string.IsNullOrWhiteSpace(codePostal)
            || !Index.Value.ParCodePostal.TryGetValue(codePostal.Trim(), out var communes))
            return null;

        // BeSt peut renvoyer une section et sa commune dans le même libellé.
        var noms = localite.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Normaliser);
        var correspondances = communes.Where(commune => noms.Any(commune.NomsNormalises.Contains))
            .Take(2).ToArray();

        return correspondances.Length == 1 ? correspondances[0] : null;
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
        string CodeIns, string[] Noms, double Latitude, double Longitude, string[] CodesPostaux, string[] Localites)
    {
        public HashSet<string> NomsNormalises { get; } = Noms.Concat(Localites).Select(Normaliser).ToHashSet();
    }
}
