namespace ImmoSphere.Domain.Core.ConditionsUtilisation;

/// <summary>Règles des conditions d'utilisation (UC 36).</summary>
public static class ReglesConditionsUtilisation
{
    /// <summary>Longueur maximale du texte d'une langue.</summary>
    public const int LongueurMaxContenu = 50_000;
}

/// <summary>
/// Une version des conditions d'utilisation : brouillon tant que <see cref="DatePublicationUtc"/> est vide.
/// Les textes sont indexés par code de langue (fr, en, de, nl) ; le français est obligatoire à la publication.
/// </summary>
public sealed record VersionConditionsUtilisation(
    int Id,
    IReadOnlyDictionary<string, string> Contenus,
    DateTimeOffset DateModificationUtc,
    DateTimeOffset? DatePublicationUtc);

/// <summary>Vue de l'administrateur : dernière version publiée et brouillon éventuel.</summary>
public sealed record EtatConditionsUtilisation(
    VersionConditionsUtilisation? Publiee,
    VersionConditionsUtilisation? Brouillon);

/// <summary>Version publique dans une langue, avec repli sur le français.</summary>
public sealed record ConditionsUtilisationPubliees(
    string Langue,
    string Contenu,
    DateTimeOffset DatePublicationUtc);

public enum ResultatPublicationConditions
{
    Publiee,
    AucunBrouillon,
    TexteFrancaisVide,
}
