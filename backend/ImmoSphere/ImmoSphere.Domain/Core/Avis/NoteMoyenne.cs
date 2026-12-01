namespace ImmoSphere.Domain.Core.Avis;

/// <summary>
/// Règle unique d'arrondi de la note moyenne, partagée par la liste des agences (UC37)
/// et les avis d'une agence (UC9) pour que les deux écrans affichent la même note.
/// </summary>
public static class NoteMoyenne
{
    /// <summary>Nombre de décimales de la note moyenne affichée (« 4,7 »).</summary>
    public const int Decimales = 1;

    /// <summary>
    /// Arrondit à <see cref="Decimales"/> décimale ; une valeur à mi-chemin va au chiffre pair
    /// (comportement par défaut de <see cref="Math.Round(double, int)"/>, déjà utilisé par la liste).
    /// </summary>
    public static double? Arrondir(double? moyenne) =>
        moyenne is { } valeur ? Math.Round(valeur, Decimales, MidpointRounding.ToEven) : null;
}
