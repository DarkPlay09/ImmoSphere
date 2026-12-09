namespace ImmoSphere.Domain.Core.Bien;

public sealed record PositionBien(double Latitude, double Longitude)
{
    public static PositionBien? DepuisCoordonnees(double? latitude, double? longitude) =>
        latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180
            ? new PositionBien(latitude.Value, longitude.Value)
            : null;
}
