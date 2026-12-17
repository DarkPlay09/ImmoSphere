namespace ImmoSphere.Infrastructure.Connectivity;

public enum StatutConfirmationAdresse
{
    Confirmee,
    Ambigue,
    Introuvable,
    CoordonneesIndisponibles,
    ServiceIndisponible
}

public sealed record AdresseBelgeBest(
    string IdentifiantBest, string Rue, string Numero, string? Boite, string CodePostal,
    string Localite, string? Commune, BuildingCoordinates? Coordonnees)
{
    public string? Region => ReferentielCommunes.TrouverRegion(null, Commune ?? Localite, CodePostal);
    public string? Province => ReferentielCommunes.TrouverProvince(null, Commune ?? Localite, CodePostal);
}

public sealed record ResultatConfirmationAdresse(
    StatutConfirmationAdresse Statut, IReadOnlyList<AdresseBelgeBest> Correspondances)
{
    public AdresseBelgeBest? AdresseConfirmee => Statut == StatutConfirmationAdresse.Confirmee
        ? Correspondances.Single()
        : null;
}
