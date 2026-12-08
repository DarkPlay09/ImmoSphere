namespace ImmoSphere.Infrastructure.Connectivity;

public sealed class VerificationCouvertureInternet(BestAddressGeocoder geocodeur, IbptFixedInternetClient clientIbpt)
{
    public async Task<IReadOnlyList<FixedInternetCoverage>?> VerifierAsync(
        string? rue, string? numero, string? codePostal, string? boite, double? latitude, double? longitude,
        CancellationToken cancellationToken)
    {
        BuildingCoordinates? coordonnees = latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180
            ? new(latitude.Value, longitude.Value)
            : await geocodeur.GeocodeAsync(rue, numero, codePostal, boite, cancellationToken);
        return coordonnees is null ? null : await clientIbpt.GetCoverageAsync(
            coordonnees.Latitude, coordonnees.Longitude, cancellationToken);
    }
}
