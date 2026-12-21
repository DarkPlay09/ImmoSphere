namespace ImmoSphere.Domain.Core.Agence;

/// <summary>
/// Listes fermées et limites du profil d'agence (UC26, US 26.1).
/// Les codes sont stables et stockés tels quels en base ; le front les traduit.
/// </summary>
public static class ReferentielGestionAgence
{
    public const int LongueurMaxNom = 120;
    public const int LongueurMaxTexte = 200;
    public const int LongueurMaxDescription = 2000;
    public const int NombreMaxPerimetres = 30;
    public const int LongueurMaxPerimetre = 60;
    public const int NombreMaxServices = 10;
    public const int AnneeFondationMin = 1800;

    public static readonly IReadOnlySet<string> Regions =
        new HashSet<string>(["WALLONIE", "BRUXELLES", "FLANDRE"]);

    public static readonly IReadOnlySet<string> FormesJuridiques =
        new HashSet<string>(["SRL", "SA", "SC", "SNC", "SCOMM", "PERSONNE_PHYSIQUE"]);

    public static readonly IReadOnlySet<string> Typologies = new HashSet<string>(
        ["APPARTEMENTS", "MAISONS_DE_MAITRE", "IMMEUBLES_DE_RAPPORT", "PROJETS_NEUFS", "PARKINGS", "COMMERCES"]);

    /// <summary>Codes ISO 639-1 des langues proposées.</summary>
    public static readonly IReadOnlySet<string> Langues =
        new HashSet<string>(["fr", "nl", "de", "en", "es", "it"]);

    public static readonly IReadOnlySet<string> Services = new HashSet<string>(
    [
        "VENTE",
        "LOCATION",
        "ESTIMATION",
        "VISITES_VIRTUELLES",
        "ACCOMPAGNEMENT_NOTARIAL",
        "GESTION_LOCATIVE",
        "SYNDIC",
        "COURTAGE_CREDIT",
        "HOME_STAGING",
        "PHOTOS_PRO",
        "CERTIFICAT_PEB",
        "CONSEIL_INVESTISSEMENT",
        "VIAGER",
        "ETAT_DES_LIEUX",
        "PROMOTION_NEUVE",
    ]);
}
