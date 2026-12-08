using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

namespace ImmoSphere.Infrastructure.Connectivity;

public sealed partial class BestAddressGeocoder(HttpClient httpClient, IMemoryCache? cache = null)
{
    public async Task<BuildingCoordinates?> GeocodeAsync(
        string? rue, string? numero, string? codePostal, string? boite = null,
        CancellationToken cancellationToken = default)
    {
        var recherche = AdresseRecherche.Creer(rue, numero, codePostal, boite);
        if (recherche is null) return null;

        var resultat = await RechercherAsync(recherche, premierPointDuBatiment: true, cancellationToken);
        return string.IsNullOrEmpty(resultat.Next)
            && resultat.Items is [{ } adresse] && recherche.Correspond(adresse)
            ? adresse.LireCoordonnees()
            : null;
    }

    public async Task<ResultatConfirmationAdresse> ConfirmerAdresseAsync(
        string? rue, string? numero, string? codePostal, string? boite = null,
        string langue = "fr", string? identifiantRueBest = null, CancellationToken cancellationToken = default)
    {
        var recherche = AdresseRecherche.Creer(rue, numero, codePostal, boite, identifiantRueBest);
        if (recherche is null || recherche.Rue?.StartsWith('~') == true
            || recherche.CodePostal.Length != 4 || !recherche.CodePostal.All(char.IsAsciiDigit))
        {
            return new(StatutConfirmationAdresse.Introuvable, []);
        }

        try
        {
            // La confirmation porte sur une adresse, y compris sa boîte, plutôt que sur le bâtiment.
            var resultat = await RechercherAsync(recherche, premierPointDuBatiment: false, cancellationToken);
            var correspondances = resultat.Items!.OfType<Adresse>().Where(recherche.Correspond).ToArray();
            var candidats = correspondances.Select(adresse => adresse.LireAdresse(langue))
                .OfType<AdresseBelgeBest>().ToArray();

            if (!string.IsNullOrEmpty(resultat.Next) || correspondances.Length > 1)
                return new(StatutConfirmationAdresse.Ambigue, candidats);

            if (correspondances.Length == 0) return new(StatutConfirmationAdresse.Introuvable, []);
            return Confirmer(candidats.SingleOrDefault());
        }
        catch (Exception exception) when (ServiceIndisponible(exception, cancellationToken))
        {
            return new(StatutConfirmationAdresse.ServiceIndisponible, []);
        }
    }

    public async Task<ResultatConfirmationAdresse> ConfirmerParIdentifiantAsync(
        string identifiantBest, string langue = "fr", CancellationToken cancellationToken = default)
    {
        string id = identifiantBest.Trim();
        if (id is "" or "." or "..") return new(StatutConfirmationAdresse.Introuvable, []);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"addresses/{Uri.EscapeDataString(id)}");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new(StatutConfirmationAdresse.Introuvable, []);

            response.EnsureSuccessStatusCode();
            Adresse? adresse = await response.Content.ReadFromJsonAsync<Adresse>(cancellationToken: cancellationToken);
            if (adresse is null || !string.Equals(adresse.Id, id, StringComparison.Ordinal)
                || string.IsNullOrWhiteSpace(adresse.Status))
                return new(StatutConfirmationAdresse.ServiceIndisponible, []);

            return adresse.Status == "current" ? Confirmer(adresse.LireAdresse(langue))
                : new(StatutConfirmationAdresse.Introuvable, []);
        }
        catch (Exception exception) when (ServiceIndisponible(exception, cancellationToken))
        {
            return new(StatutConfirmationAdresse.ServiceIndisponible, []);
        }
    }

    private static ResultatConfirmationAdresse Confirmer(AdresseBelgeBest? adresse) => adresse is null
        ? new(StatutConfirmationAdresse.ServiceIndisponible, [])
        : new(adresse.Coordonnees is null ? StatutConfirmationAdresse.CoordonneesIndisponibles
            : StatutConfirmationAdresse.Confirmee, [adresse]);

    private static bool ServiceIndisponible(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or JsonException
        || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested;

    private async Task<AddressSearchResponse> RechercherAsync(
        AdresseRecherche recherche, bool premierPointDuBatiment, CancellationToken cancellationToken)
    {
        string uri = QueryHelpers.AddQueryString("addresses", new Dictionary<string, string?>
        {
            ["postCode"] = recherche.CodePostal,
            ["streetName"] = recherche.Rue,
            ["streetId"] = recherche.IdentifiantRueBest,
            ["houseNumber"] = recherche.Numero,
            ["boxNumber"] = recherche.Boite,
            ["firstOfBuilding"] = premierPointDuBatiment && recherche.Boite is null ? "true" : null,
            ["status"] = "current"
        });

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        AddressSearchResponse? result = await response.Content.ReadFromJsonAsync<AddressSearchResponse>(
            cancellationToken: cancellationToken);
        if (result?.Items is null)
        {
            throw new JsonException("La réponse BeSt Address ne contient pas de liste d’adresses.");
        }

        return result;
    }

    private sealed record AdresseRecherche(
        string? Rue, string Numero, string CodePostal, string? Boite, string? IdentifiantRueBest)
    {
        public static AdresseRecherche? Creer(
            string? rue, string? numero, string? codePostal, string? boite, string? identifiantRueBest = null)
        {
            if (string.IsNullOrWhiteSpace(numero) || string.IsNullOrWhiteSpace(codePostal)) return null;

            string? id = string.IsNullOrWhiteSpace(identifiantRueBest) ? null : identifiantRueBest.Trim();
            if (id is null && (string.IsNullOrWhiteSpace(rue) || rue.Contains('*'))) return null;

            return new(id is null ? rue?.Trim() : null, numero.Trim(), codePostal.Trim(),
                string.IsNullOrWhiteSpace(boite) ? null : boite.Trim(), id);
        }

        public bool Correspond(Adresse adresse) => adresse.Status == "current"
            && adresse.HasPostalInfo?.PostCode == CodePostal
            && string.Equals(adresse.HouseNumber, Numero, StringComparison.OrdinalIgnoreCase)
            && (Boite is null || string.Equals(adresse.BoxNumber, Boite, StringComparison.OrdinalIgnoreCase))
            && (IdentifiantRueBest is null
                || string.Equals(adresse.HasStreetName?.Id, IdentifiantRueBest, StringComparison.Ordinal));
    }

    private sealed record AddressSearchResponse(Adresse?[]? Items, string? Next);
    private sealed record Adresse(
        string? Id, string? Status, string? HouseNumber, string? BoxNumber, PostalInfo? HasPostalInfo,
        EntiteNommee? HasStreetName, EntiteNommee? HasMunicipality, EntiteNommee? HasPartOfMunicipality,
        AddressPosition? AddressPosition)
    {
        public BuildingCoordinates? LireCoordonnees() => AddressPosition?.Wgs84 is
            { Lat: double latitude and >= -90 and <= 90, Long: double longitude and >= -180 and <= 180 }
            ? new(latitude, longitude) : null;

        public AdresseBelgeBest? LireAdresse(string langue)
        {
            string? rue = HasStreetName?.Name?.Lire(langue);
            string? commune = HasMunicipality?.Name?.Lire(langue);
            string? localite = HasPartOfMunicipality?.Name?.Lire(langue) ?? HasPostalInfo?.Name?.Lire(langue) ?? commune;
            if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(HouseNumber)
                || HasPostalInfo?.PostCode is not { } codePostal || rue is null || localite is null)
                return null;

            return new(Id, rue, HouseNumber, BoxNumber, codePostal, localite, commune, LireCoordonnees());
        }
    }

    private sealed record PostalInfo(string? PostCode, NomMultilingue? Name);
    private sealed record EntiteNommee(NomMultilingue? Name, string? Id);
    private sealed record NomMultilingue(string? Fr, string? Nl, string? De)
    {
        public string? Lire(string langue)
        {
            string? prefere = langue.ToLowerInvariant() switch { "nl" => Nl, "de" => De, _ => Fr };
            return new[] { prefere, Fr, Nl, De }.FirstOrDefault(nom => !string.IsNullOrWhiteSpace(nom));
        }
    }
    private sealed record AddressPosition(Wgs84Position? Wgs84);
    private sealed record Wgs84Position(double? Lat, double? Long);
}

public sealed record BuildingCoordinates(double Latitude, double Longitude);
