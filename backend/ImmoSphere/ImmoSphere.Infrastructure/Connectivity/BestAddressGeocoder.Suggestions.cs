using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

namespace ImmoSphere.Infrastructure.Connectivity;

public sealed partial class BestAddressGeocoder
{
    private const int MaximumSuggestions = 8;
    private static readonly TimeSpan DureeCacheRues = TimeSpan.FromHours(1);

    public async Task<IReadOnlyList<SuggestionRueBest>?> SuggererRuesAsync(
        string codePostal, string texte, string langue = "fr", CancellationToken cancellationToken = default)
    {
        texte = texte.Trim();
        try
        {
            var cleCache = (typeof(BestAddressGeocoder), codePostal);
            if (cache is null || !cache.TryGetValue(cleCache, out IReadOnlyList<RueBest>? rues) || rues is null)
            {
                rues = await ChargerRuesAsync(codePostal, cancellationToken);
                cache?.Set(cleCache, rues, DureeCacheRues);
            }

            return rues.Select(rue => (Rue: rue, Rang: Rang(rue.Name!, texte)))
                .Where(rue => rue.Rang < 2)
                .Select(rue => (rue.Rang, Suggestion: new SuggestionRueBest(rue.Rue.Id!, rue.Rue.Name!.Lire(langue)!,
                    codePostal, rue.Rue.IsAssignedBy?.Name?.Lire(langue))))
                .OrderBy(item => item.Rang)
                .ThenBy(item => item.Suggestion.Rue, StringComparer.InvariantCultureIgnoreCase)
                .ThenBy(item => item.Suggestion.IdentifiantRueBest, StringComparer.Ordinal)
                .Take(MaximumSuggestions)
                .Select(item => item.Suggestion)
                .ToArray();
        }
        catch (Exception exception) when (ServiceIndisponible(exception, cancellationToken))
        {
            return null;
        }
    }

    private async Task<IReadOnlyList<RueBest>> ChargerRuesAsync(string codePostal, CancellationToken cancellationToken)
    {
        var rues = new Dictionary<string, RueBest>(StringComparer.Ordinal);
        var liensSuivants = new HashSet<string>(StringComparer.Ordinal);
        for (int page = 1; ; page++)
        {
            string chemin = QueryHelpers.AddQueryString("streets", new Dictionary<string, string?>
            {
                ["postCode"] = codePostal,
                ["status"] = "current",
                ["embed"] = "true",
                ["page"] = page.ToString(CultureInfo.InvariantCulture)
            });
            using var request = new HttpRequestMessage(HttpMethod.Get, chemin);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            using var response = await httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            var resultat = await response.Content.ReadFromJsonAsync<PageRues>(cancellationToken: cancellationToken);
            if (resultat?.Items is null)
                throw new JsonException("La réponse BeSt Address ne contient pas de liste de rues.");

            foreach (RueBest? rue in resultat.Items)
            {
                if (rue is { Status: "current" } && !string.IsNullOrWhiteSpace(rue.Id)
                    && rue.Name?.Lire("fr") is not null)
                    rues.TryAdd(rue.Id, rue);
            }

            if (string.IsNullOrEmpty(resultat.Next)) return rues.Values.ToArray();
            if (!liensSuivants.Add(resultat.Next))
                throw new JsonException("La pagination des rues BeSt Address contient un lien répété.");
        }
    }

    private static int Rang(NomMultilingue nom, string texte)
    {
        const CompareOptions options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        CompareInfo comparaison = CultureInfo.InvariantCulture.CompareInfo;
        var noms = new[] { nom.Fr, nom.Nl, nom.De }.OfType<string>();
        if (noms.Any(nomRue => comparaison.IsPrefix(nomRue, texte, options))) return 0;
        return noms.Any(nomRue => comparaison.IndexOf(nomRue, texte, options) >= 0) ? 1 : 2;
    }

    private sealed record PageRues(RueBest?[]? Items, string? Next);
    private sealed record RueBest(string? Id, string? Status, NomMultilingue? Name, EntiteNommee? IsAssignedBy);
}

public sealed record SuggestionRueBest(string IdentifiantRueBest, string Rue, string CodePostal, string? Commune)
{
    public string? Province => ReferentielCommunes.TrouverProvince(null, Commune, CodePostal);
}
