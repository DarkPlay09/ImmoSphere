namespace ImmoSphere.Domain.Core.Admin;

/// <summary>Constantes stables de la vue administrateur « Toutes les annonces » (KAN-450).</summary>
public static class ReglesAnnoncesAdmin
{
    public const string MotifSuppressionDirecte = "Retrait administratif sans signalement préalable";

    public const string CodeEtatPubliee = "publiee";
    public const string CodeEtatBrouillon = "brouillon";
    public const string CodeEtatSousOption = "sous_option";
    public const string CodeEtatVendu = "vendu";
    public const string CodeEtatLoue = "loue";
    public const string CodeEtatArchive = "archive";
    public const string CodeEtatRetiree = "retiree";
    public const string CodeEtatRetireeModeration = "retiree_moderation";
}

public enum FiltreEtatAnnonceAdmin
{
    Tous,
    Publiee,
    Brouillon,
    SousOption,
    Vendu,
    Loue,
    Archive,
    Retiree,
}

public enum FiltreSignalementAnnonce
{
    Tous,
    Signalees,
    NonSignalees,
}

/// <summary>Critères bruts envoyés par l'API pour filtrer et paginer toutes les annonces.</summary>
public sealed record FiltresAnnoncesAdmin(
    string? Recherche,
    string? Etat,
    int? AgenceId,
    string? Signalement,
    int Page,
    int TaillePage);

/// <summary>Critères validés transmis au repository pour une exécution SQL côté base.</summary>
public sealed record RechercheAnnoncesAdmin(
    string? Texte,
    FiltreEtatAnnonceAdmin Etat,
    int? AgenceId,
    FiltreSignalementAnnonce Signalement,
    int Page,
    int TaillePage);

/// <summary>Option de filtre d'agence retournée pour alimenter la liste déroulante.</summary>
public sealed record OptionAgenceAdmin(int Id, string Nom);

/// <summary>Ligne résumée d'une annonce dans la vue administrateur « Toutes les annonces ».</summary>
public sealed record AnnonceAdminResume(
    int BienId,
    string Reference,
    string Titre,
    string? Localite,
    string? CodePostal,
    string? ImageUrl,
    decimal? Prix,
    string AnnonceurNom,
    int? AgenceId,
    string? AgenceNom,
    TypeAnnonceurModeration TypeAnnonceur,
    string EtatCode,
    DateTimeOffset? DatePublicationUtc,
    int NombreSignalements);

/// <summary>Page paginée de toutes les annonces côté administrateur.</summary>
public sealed record PageAnnoncesAdmin(
    IReadOnlyList<AnnonceAdminResume> Elements,
    int Total,
    int Page,
    int TaillePage,
    int TotalPages,
    IReadOnlyList<OptionAgenceAdmin> Agences);

/// <summary>Résultat enrichi d'un retrait administratif pour journalisation structurée.</summary>
public sealed record ResultatRetraitAnnonceAdmin(
    int AdminId,
    int BienId,
    int? AgenceId,
    DecisionModeration Decision);
