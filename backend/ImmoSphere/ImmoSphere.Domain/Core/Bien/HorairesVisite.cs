namespace ImmoSphere.Domain.Core.Bien;

public static class HorairesVisite
{
    private static readonly TimeZoneInfo FuseauHoraire = TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels");

    public static DateOnly GetDateLocale(DateTimeOffset instant)
    {
        var dateLocale = TimeZoneInfo.ConvertTime(instant, FuseauHoraire);
        
        return DateOnly.FromDateTime(dateLocale.DateTime);
    }

    public static DateTime? ConvertirEnUtc(DateOnly date, TimeOnly heure)
    {
        var dateHeureLocale = date.ToDateTime(heure, DateTimeKind.Unspecified);

        if (FuseauHoraire.IsInvalidTime(dateHeureLocale) || FuseauHoraire.IsAmbiguousTime(dateHeureLocale))
        {
            return null;
        }
        
        return TimeZoneInfo.ConvertTimeToUtc(dateHeureLocale, FuseauHoraire);
    }

    public static bool Chevauche(
        DateTime debutExistant,
        int? dureeExistanteMinutes,
        DateTime debutNouveau,
        DateTime finNouveau)
    {
        return debutExistant < finNouveau
               && (
                   dureeExistanteMinutes is null
                   || dureeExistanteMinutes <= 0
                   || debutExistant.AddMinutes(dureeExistanteMinutes.Value) > debutNouveau);
    }
}