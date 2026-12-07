namespace ImmoSphere.Infrastructure.Connectivity;

public sealed class VerificationCouvertureInternet(BestAddressGeocoder geocodeur, IbptFixedInternetClient clientIbpt)
{
    public async Task<IReadOnlyList<FixedInternetCoverage>?> VerifierAsync(
        string? rue, string? numero, string? codePostal, string? boite, CancellationToken cancellationToken)
    {
        BuildingCoordinates? coordonnees = await geocodeur.GeocodeAsync(rue, numero, codePostal, boite, cancellationToken);
        return coordonnees is null ? null : await clientIbpt.GetCoverageAsync(
            coordonnees.Latitude, coordonnees.Longitude, cancellationToken);
    }
}
