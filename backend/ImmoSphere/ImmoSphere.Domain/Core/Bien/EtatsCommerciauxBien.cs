namespace ImmoSphere.Domain.Core.Bien;

public static class EtatsCommerciauxBien
{
    public const string Disponible = "Disponible";
    public const string SousOption = "Sous option";
    public const string Vendu = "Vendu";
    public const string Loue = "Loué";

    public static bool EstValide(string? etat)
    {
        return etat is Disponible
            or SousOption
            or Vendu
            or Loue;
    }

    public static bool EstIndisponible(string? etat)
    {
        return etat is Vendu or Loue;
    }

    public static bool AutoriseVisites(string? etat)
    {
        return Normaliser(etat) is Disponible or SousOption;
    }

    public static string? Normaliser(string? etat)
    {
        if (etat is null)
        {
            return Disponible;
        }

        return etat.Trim() switch
        {
            "À vendre" => Disponible,
            "À louer" => Disponible,
            Disponible => Disponible,
            SousOption => SousOption,
            Vendu => Vendu,
            Loue => Loue,
            _ => null
        };
    }
}