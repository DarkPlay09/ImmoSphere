namespace ImmoSphere.Domain.Core.Bien;

public static class TypesTransactionBien
{
    public const string Vente = "Vente";
    public const string Location = "Location";
    public const string Viager = "Viager";

    public static bool EstValide(string? typeTransaction)
    {
        return typeTransaction is Vente
            or Location
            or Viager;
    }

    public static bool EstVente(string? typeTransaction)
    {
        return typeTransaction is Vente or Viager;
    }
}