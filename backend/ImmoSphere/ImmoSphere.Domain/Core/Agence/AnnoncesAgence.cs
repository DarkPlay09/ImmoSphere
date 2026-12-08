using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Core.Agence;

/// <summary>Onglets de la liste des annonces de l'agence (UC26, US 26.3).</summary>
public enum StatutFiltreAnnonce
{
    Publiee,
    Brouillon,
    /// <summary>Retirée par l'annonceur ou par la modération.</summary>
    Retiree,
    /// <summary>Bien dont l'état de vente est « Archivé ».</summary>
    Archivee,
}

/// <summary>Ordre de la liste : la plus récemment créée d'abord, ou par prix.</summary>
public enum TriAnnoncesAgence
{
    PlusRecentes,
    PrixCroissant,
    PrixDecroissant,
}

/// <summary>
/// Filtres tels que reçus du client, avant validation par le service.
/// L'agence n'en fait jamais partie : elle vient de l'utilisateur connecté.
/// </summary>
public sealed record FiltresAnnoncesAgence(
    string? Texte = null,
    int? AgentId = null,
    string? Statut = null,
    int? TypeTransactionId = null,
    int? TypeBienId = null,
    string? Tri = null,
    int? Page = null,
    int? TaillePage = null);

/// <summary>Critères validés, appliqués par la base.</summary>
public sealed record RechercheAnnoncesAgence(
    string? Texte,
    int? AgentId,
    StatutFiltreAnnonce? Statut,
    int? TypeTransactionId,
    int? TypeBienId,
    TriAnnoncesAgence Tri,
    int Page,
    int TaillePage);

/// <summary>Contexte de lecture : l'agence et le périmètre viennent de la session, la date du serveur.</summary>
public sealed record ContexteAnnoncesAgence(int AgenceId, string IdentityUserId, DateTime DebutTrimestreUtc, int? AgentId = null);

/// <summary>Agent annonceur d'une annonce : nom et photo seulement.</summary>
public sealed record AgentResponsableAnnonce(int Id, string Prenom, string Nom, string? Photo);

/// <summary>Adresse affichée dans la liste (la rue est masquée si l'adresse est confidentielle).</summary>
public sealed record AdresseAnnonceAgence(string? Rue, string? CodePostal, string? Localite);

/// <summary>Prix et éléments de calcul du prix au mètre carré.</summary>
public sealed record PrixAnnonceAgence(decimal? Montant, decimal? SurfaceHabitable, string TypeTransaction);

/// <summary>Annonce de l'agence telle qu'elle apparaît dans la liste du gestionnaire.</summary>
public sealed record AnnonceAgence(
    int Id,
    string Titre,
    string? ImagePrincipale,
    AdresseAnnonceAgence Adresse,
    PrixAnnonceAgence Prix,
    StatutAnnonce StatutPublication,
    string? EtatCommercial,
    bool EstArchivee,
    DateTime? DerniereModificationUtc,
    AgentResponsableAnnonce Agent,
    bool EstAnnonceDuGestionnaire);

/// <summary>Nombre d'annonces par onglet, avec la recherche et les autres filtres appliqués.</summary>
public sealed record CompteursAnnoncesAgence(int Toutes, int Publiees, int Brouillons, int Retirees, int Archivees)
{
    public static readonly CompteursAnnoncesAgence Aucun = new(0, 0, 0, 0, 0);
}

/// <summary>Indicateurs des cartes du haut, sur toute l'agence (sans filtre).</summary>
public sealed record IndicateursAnnoncesAgence(int Actives, int SousOption, int Brouillons, int VendusCeTrimestre)
{
    public static readonly IndicateursAnnoncesAgence Aucun = new(0, 0, 0, 0);
}

/// <summary>Une page de la liste, son total et ses compteurs.</summary>
public sealed record PageAnnoncesAgence(
    IReadOnlyList<AnnonceAgence> Annonces,
    int Total,
    int Page,
    int TaillePage,
    CompteursAnnoncesAgence Compteurs,
    IndicateursAnnoncesAgence Indicateurs);

/// <summary>Limites et codes stables de la liste des annonces de l'agence.</summary>
public static class ReferentielAnnoncesAgence
{
    public const int TaillePageParDefaut = 10;

    /// <summary>Taille maximale d'une page : une valeur plus grande est ramenée à cette limite.</summary>
    public const int TaillePageMax = 50;

    public const int LongueurMaxRecherche = 100;

    /// <summary>Libellé de l'état de vente des biens archivés (référentiel <c>etat_vente</c>).</summary>
    public const string EtatVenteArchive = "Archivé";

    public static readonly IReadOnlyDictionary<string, StatutFiltreAnnonce> CodesStatut =
        new Dictionary<string, StatutFiltreAnnonce>
        {
            ["PUBLIEE"] = StatutFiltreAnnonce.Publiee,
            ["BROUILLON"] = StatutFiltreAnnonce.Brouillon,
            ["RETIREE"] = StatutFiltreAnnonce.Retiree,
            ["ARCHIVEE"] = StatutFiltreAnnonce.Archivee,
        };

    public static readonly IReadOnlyDictionary<string, TriAnnoncesAgence> CodesTri =
        new Dictionary<string, TriAnnoncesAgence>
        {
            ["RECENTES"] = TriAnnoncesAgence.PlusRecentes,
            ["PRIX_CROISSANT"] = TriAnnoncesAgence.PrixCroissant,
            ["PRIX_DECROISSANT"] = TriAnnoncesAgence.PrixDecroissant,
        };
}
