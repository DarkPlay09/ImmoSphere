namespace ImmoSphere.Domain.Core.Avis;

/// <summary>
/// Avis reçu par l'agence, vu par son gestionnaire (UC26, US 26.6) : l'avis tel qu'il est affiché (UC9)
/// et le bien de la vente évaluée (UC13), <c>null</c> si l'avis n'est lié à aucune vente.
/// </summary>
public sealed record AvisRecuParAgence(AvisAgence Avis, BienVenduAvis? BienVendu);

/// <summary>Bien de la vente évaluée : code stable de son type (traduit par le front) et sa localité.</summary>
public sealed record BienVenduAvis(string CodeTypeBien, string? Localite);

/// <summary>Recherche (prénom de l'auteur, commentaire ou localité du bien, sans casse) et page demandée, appliquées par la base.</summary>
public sealed record RechercheAvisAgence(string? Texte, int Offset, int Nombre);

/// <summary>Nombre total d'avis qui correspondent à la recherche et avis de la page demandée.</summary>
public sealed record ResultatRechercheAvis(int Total, IReadOnlyList<AvisRecuParAgence> Avis);

/// <summary>Une page des avis de l'agence du gestionnaire, avec le résumé de tous ses avis (non filtré).</summary>
public sealed class PageAvisGestionAgence
{
    /// <summary>Même résumé que la page publique (UC9) : même moyenne et même arrondi.</summary>
    public ResumeAvis Resume { get; init; } = new();

    public int Page { get; init; }

    public int TaillePage { get; init; }

    /// <summary>Nombre d'avis qui correspondent à la recherche, toutes pages confondues.</summary>
    public int NombreResultats { get; init; }

    /// <summary>Avis de la page, du plus récent au plus ancien (puis par identifiant décroissant).</summary>
    public IReadOnlyList<AvisRecuParAgence> Avis { get; init; } = [];
}

/// <summary>Limites et codes stables des avis de l'espace de gestion.</summary>
public static class ReferentielAvisGestion
{
    public const int LongueurMaxRecherche = 100;

    /// <summary>Code d'un type de bien absent de <see cref="CodesTypeBien"/>.</summary>
    public const string CodeTypeBienAutre = "AUTRE";

    /// <summary>Libellés des types de bien (table <c>type_bien</c>) → codes stables échangés avec le front.</summary>
    private static readonly IReadOnlyDictionary<string, string> CodesTypeBien =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Maison"] = "MAISON",
            ["Appartement"] = "APPARTEMENT",
            ["Studio"] = "STUDIO",
            ["Villa"] = "VILLA",
            ["Terrain"] = "TERRAIN",
            ["Commerce / Bureau"] = "COMMERCE_BUREAU",
        };

    public static string CodeTypeBien(string? libelle) =>
        libelle is not null && CodesTypeBien.TryGetValue(libelle.Trim(), out var code) ? code : CodeTypeBienAutre;
}
