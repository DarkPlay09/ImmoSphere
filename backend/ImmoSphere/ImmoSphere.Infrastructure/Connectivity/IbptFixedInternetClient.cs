using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace ImmoSphere.Infrastructure.Connectivity;

public sealed class IbptFixedInternetClient(HttpClient httpClient)
{
    internal static readonly IReadOnlyList<(string Code, string Name, string Layer)> Operators =
    [
        ("proximus", "Proximus", "dp_landline_details:Proximus"),
        ("voo", "VOO / Orange", "dp_landline_details:VOO"),
        ("wyre", "Telenet / Wyre", "dp_landline_details:Wyre")
    ];

    private const double BoundingBoxHalfSizeDegrees = 0.001;
    private const double BuildingMatchDistanceMeters = 10;
    private const double EarthRadiusMeters = 6_371_000;

    public async Task<IReadOnlyList<FixedInternetCoverage>> GetCoverageAsync(
        double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        if (latitude is not (>= -90 and <= 90)) throw new ArgumentOutOfRangeException(nameof(latitude));
        if (longitude is not (>= -180 and <= 180)) throw new ArgumentOutOfRangeException(nameof(longitude));

        string bbox = FormattableString.Invariant(
            $"{longitude - BoundingBoxHalfSizeDegrees},{latitude - BoundingBoxHalfSizeDegrees},{longitude + BoundingBoxHalfSizeDegrees},{latitude + BoundingBoxHalfSizeDegrees}");

        FixedInternetCoverage?[] coverage = await Task.WhenAll(Operators.Select(network =>
            GetLayerCoverageAsync(network, bbox, latitude, longitude, cancellationToken)));

        return coverage.OfType<FixedInternetCoverage>().ToArray();
    }

    private async Task<FixedInternetCoverage?> GetLayerCoverageAsync(
        (string Code, string Name, string Layer) network, string bbox, double latitude, double longitude,
        CancellationToken cancellationToken)
    {
        string request = QueryHelpers.AddQueryString("geoserver/wms", new Dictionary<string, string?>
        {
            ["SERVICE"] = "WMS",
            ["VERSION"] = "1.1.1",
            ["REQUEST"] = "GetFeatureInfo",
            ["LAYERS"] = network.Layer,
            ["QUERY_LAYERS"] = network.Layer,
            ["SRS"] = "EPSG:4326",
            ["BBOX"] = bbox,
            ["WIDTH"] = "101",
            ["HEIGHT"] = "101",
            ["X"] = "50",
            ["Y"] = "50",
            ["FORMAT"] = "image/png",
            ["INFO_FORMAT"] = "application/json",
            ["STYLES"] = "",
            ["FEATURE_COUNT"] = "10"
        });

        using HttpResponseMessage response = await httpClient.GetAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        FeatureCollection? coverage = await response.Content.ReadFromJsonAsync<FeatureCollection>(
            cancellationToken: cancellationToken);
        if (coverage is not { Type: "FeatureCollection", Features: not null })
        {
            throw new JsonException("L’IBPT n’a pas renvoyé une collection GeoJSON.");
        }

        Feature? closest = null;
        double closestDistance = double.PositiveInfinity;
        foreach (Feature? feature in coverage.Features)
        {
            if (feature?.Geometry is not { Type: "Point", Coordinates: [var pointLongitude, var pointLatitude, ..] })
            {
                throw new JsonException("La couche fixe de l’IBPT contient un point invalide.");
            }

            double distance = DistanceMeters(latitude, longitude, pointLatitude, pointLongitude);
            if (distance < closestDistance)
            {
                closest = feature;
                closestDistance = distance;
            }
        }

        // GetFeatureInfo peut aussi renvoyer les points des bâtiments voisins.
        if (closest is null || closestDistance > BuildingMatchDistanceMeters) return null;

        CoverageProperties properties = closest.Properties
            ?? throw new JsonException("Le point de couverture de l’IBPT est dépourvu de propriétés.");
        return new FixedInternetCoverage(
            network.Code, network.Name, properties.Network, properties.Technology, properties.Download, properties.Upload);
    }

    private static double DistanceMeters(
        double latitude, double longitude, double pointLatitude, double pointLongitude)
    {
        const double degreesToRadians = Math.PI / 180;
        double x = (pointLongitude - longitude) * Math.Cos(latitude * degreesToRadians);
        double y = pointLatitude - latitude;
        return Math.Sqrt(x * x + y * y) * degreesToRadians * EarthRadiusMeters;
    }

    private sealed record FeatureCollection(string? Type, Feature?[]? Features);
    private sealed record Feature(Point? Geometry, CoverageProperties? Properties);
    private sealed record Point(string? Type, double[]? Coordinates);
    private sealed record CoverageProperties(
        string? Network, string? Technology, string? Download, string? Upload);
}

public sealed record FixedInternetCoverage(
    string OperatorCode,
    string NetworkOperator,
    string? Network,
    string? Technology,
    string? DownloadRange,
    string? UploadRange);
