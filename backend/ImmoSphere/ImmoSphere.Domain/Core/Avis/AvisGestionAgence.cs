namespace ImmoSphere.Domain.Core.Avis;

/// <summary>Filtre d'état de réponse sur les avis de l'agence (UC23).</summary>
public enum StatutReponseAvis
{
    Tous,
    SansReponse,
    AvecReponse,
}

/// <summary>Réponse officielle publiée par l'agence sous un avis client (UC23).</summary>
public sealed record ReponseAvis(
    string Texte,
    string NomAuteur,
    DateTime DatePublication,
    DateTime? DateModification);

/// <summary>Indicateurs d'engagement calculés sur tous les avis de l'agence (non filtrés).</summary>
public sealed record EngagementAvis(
    int NombreAvis,
    int NombreReponses,
    int NombreSansReponse,
    int TauxReponse)
{
    public static EngagementAvis Calculer(int nombreAvis, int nombreReponses)
    {
        int total = Math.Max(0, nombreAvis);
        int reponses = Math.Clamp(nombreReponses, 0, total);
        int sansReponse = total - reponses;
        int taux = total == 0
            ? 0
            : (int)Math.Round(reponses * 100.0 / total, MidpointRounding.AwayFromZero);

        return new EngagementAvis(total, reponses, sansReponse, taux);
    }
}

/// <summary>
/// Avis reçu par l'agence, vu par son gestionnaire (UC26, US 26.6 + UC23) : l'avis tel qu'il est affiché (UC9),
/// le bien de la vente évaluée (UC13) et la réponse officielle éventuelle de l'agence.
/// </summary>
public sealed record AvisRecuParAgence(
    AvisAgence Avis,
    BienVenduAvis? BienVendu,
    ReponseAvis? Reponse = null);

/// <summary>Bien de la vente évaluée : code stable de son type (traduit par le front) et sa localité.</summary>
public sealed record BienVenduAvis(string CodeTypeBien, string? Localite);

/// <summary>Recherche (prénom de l'auteur, commentaire ou localité du bien, sans casse), état de réponse et page demandée, appliqués par la base.</summary>
public sealed record RechercheAvisAgence(
    string? Texte,
    int Offset,
    int Nombre,
    StatutReponseAvis Statut = StatutReponseAvis.Tous);

/// <summary>Nombre total d'avis qui correspondent aux filtres et avis de la page demandée.</summary>
public sealed record ResultatRechercheAvis(int Total, IReadOnlyList<AvisRecuParAgence> Avis);

/// <summary>Une page des avis de l'agence du gestionnaire, avec le résumé et l'engagement de tous ses avis (non filtrés).</summary>
public sealed class PageAvisGestionAgence
{
    /// <summary>Même résumé que la page publique (UC9) : même moyenne et même arrondi.</summary>
    public ResumeAvis Resume { get; init; } = new();

    /// <summary>Nombre d'avis traités, en attente et taux de réponse sur tous les avis de l'agence.</summary>
    public EngagementAvis Engagement { get; init; } = new(0, 0, 0, 0);

    public int Page { get; init; }

    public int TaillePage { get; init; }

    /// <summary>Nombre d'avis qui correspondent aux filtres, toutes pages confondues.</summary>
    public int NombreResultats { get; init; }

    /// <summary>Avis de la page, du plus récent au plus ancien (puis par identifiant décroissant).</summary>
    public IReadOnlyList<AvisRecuParAgence> Avis { get; init; } = [];
}

/// <summary>Limites et codes stables des avis de l'espace de gestion.</summary>
public static class ReferentielAvisGestion
{
    public const int LongueurMaxRecherche = 100;

    /// <summary>Longueur maximale d'une réponse officielle, reprise de la maquette (1 000 caractères).</summary>
    public const int LongueurMaxReponse = 1000;

    /// <summary>Code d'un type de bien absent de <see cref="CodesTypeBien"/>.</summary>
    public const string CodeTypeBienAutre = "AUTRE";

    private static readonly IReadOnlyDictionary<string, StatutReponseAvis> CodesStatut =
        new Dictionary<string, StatutReponseAvis>(StringComparer.OrdinalIgnoreCase)
        {
            ["tous"] = StatutReponseAvis.Tous,
            ["sans_reponse"] = StatutReponseAvis.SansReponse,
            ["avec_reponse"] = StatutReponseAvis.AvecReponse,
        };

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

    /// <summary>Convertit le paramètre <c>statut</c> (<c>tous</c>, <c>sans_reponse</c>, <c>avec_reponse</c>) ; vide vaut <c>Tous</c>.</summary>
    public static bool TryParseStatut(string? valeur, out StatutReponseAvis statut)
    {
        if (string.IsNullOrWhiteSpace(valeur))
        {
            statut = StatutReponseAvis.Tous;
            return true;
        }

        return CodesStatut.TryGetValue(valeur.Trim(), out statut);
    }
}
