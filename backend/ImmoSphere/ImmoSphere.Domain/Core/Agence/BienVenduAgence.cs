namespace ImmoSphere.Domain.Core.Agence;

/// <summary>
/// Aperçu public d'un bien vendu récemment par une agence (UC37, US 37.2).
/// Aucun prix ni adresse exacte (rue, numéro, boîte) n'est exposé.
/// </summary>
public sealed record BienVenduAgence(
    int Id,
    string Titre,
    string? ImagePrincipale,
    string TypeBien,
    string Localite);
