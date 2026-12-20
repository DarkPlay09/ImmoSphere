namespace ImmoSphere.Domain.Core.Agence;

/// <summary>
/// Aperçu public d'un bien actuellement proposé (à vendre ou à louer) par une agence (UC37, KAN-454).
/// Aucune adresse exacte (rue, numéro, boîte) n'est exposée.
/// </summary>
public sealed record BienDisponibleAgence(
    int Id,
    string Titre,
    string? ImagePrincipale,
    decimal? Prix,
    string TypeBien,
    string TypeTransaction,
    string Localite,
    string? CodePostal);
