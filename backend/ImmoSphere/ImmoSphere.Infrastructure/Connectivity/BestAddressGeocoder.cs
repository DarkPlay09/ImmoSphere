using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace ImmoSphere.Infrastructure.Connectivity;

public sealed class BestAddressGeocoder(HttpClient httpClient)
{
    public async Task<BuildingCoordinates?> GeocodeAsync(
        string? rue, string? numero, string? codePostal, string? boite = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rue) || string.IsNullOrWhiteSpace(numero)
            || string.IsNullOrWhiteSpace(codePostal) || rue.Contains('*'))
        {
            return null;
        }

        string postalCode = codePostal.Trim();
        string houseNumber = numero.Trim();
        string? boxNumber = string.IsNullOrWhiteSpace(boite) ? null : boite.Trim();
        string uri = QueryHelpers.AddQueryString("addresses", new Dictionary<string, string?>
        {
            ["postCode"] = postalCode,
            ["streetName"] = rue.Trim(),
            ["houseNumber"] = houseNumber,
            ["boxNumber"] = boxNumber,
            ["firstOfBuilding"] = boxNumber is null ? "true" : null,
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

        if (!string.IsNullOrEmpty(result.Next)
            || result.Items is not [{ Status: "current" } match]
            || match.HasPostalInfo?.PostCode != postalCode
            || !string.Equals(match.HouseNumber, houseNumber, StringComparison.OrdinalIgnoreCase)
            || (boxNumber is not null && !string.Equals(match.BoxNumber, boxNumber, StringComparison.OrdinalIgnoreCase))
            || match.AddressPosition?.Wgs84 is not { Lat: double latitude, Long: double longitude }
            || latitude is not (>= -90 and <= 90)
            || longitude is not (>= -180 and <= 180))
        {
            return null;
        }

        return new BuildingCoordinates(latitude, longitude);
    }

    private sealed record AddressSearchResponse(Address?[]? Items, string? Next);
    private sealed record Address(
        string? Status, string? HouseNumber, string? BoxNumber, PostalInfo? HasPostalInfo, AddressPosition? AddressPosition);
    private sealed record PostalInfo(string? PostCode);
    private sealed record AddressPosition(Wgs84Position? Wgs84);
    private sealed record Wgs84Position(double? Lat, double? Long);
}

public sealed record BuildingCoordinates(double Latitude, double Longitude);
