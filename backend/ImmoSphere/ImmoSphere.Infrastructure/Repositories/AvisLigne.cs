namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Projection SQL d'un avis : seules les colonnes affichées, avec le prénom et le nom de l'auteur
/// (le nom n'est jamais exposé tel quel, voir <see cref="Mappers.AvisMapper"/>).
/// </summary>
public sealed class AvisLigne
{
    public int Id { get; init; }
    public int Note { get; init; }
    public string? Libelle { get; init; }
    public DateTime DatePublication { get; init; }
    public string? PrenomAuteur { get; init; }
    public string? NomAuteur { get; init; }
}
