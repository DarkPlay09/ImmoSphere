using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Infrastructure.Repositories;

namespace ImmoSphere.Infrastructure.Mappers;

/// <summary>Projection SQL d'un avis → modèle du domaine.</summary>
public static class AvisMapper
{
    public static AvisAgence AvisToDomain(AvisLigne ligne) => new()
    {
        Id = ligne.Id,
        NomAuteur = NomAffiche(ligne.PrenomAuteur, ligne.NomAuteur),
        Note = ligne.Note,
        Commentaire = ligne.Libelle?.Trim() ?? string.Empty,
        DatePublication = EnUtc(ligne.DatePublication),
    };

    /// <summary>
    /// « Prénom + initiale du nom » (« Marie D. ») : le nom complet n'est jamais exposé (RGPD).
    /// Vide si la personne est inconnue. Partagé avec <see cref="AchatAvisMapper"/>.
    /// </summary>
    internal static string NomAffiche(string? prenom, string? nom)
    {
        string prenomAffiche = prenom?.Trim() ?? string.Empty;
        string nomTrime = nom?.Trim() ?? string.Empty;
        string initiale = nomTrime.Length == 0 ? string.Empty : $"{char.ToUpperInvariant(nomTrime[0])}.";

        return $"{prenomAffiche} {initiale}".Trim();
    }

    /// <summary>
    /// PostgreSQL (<c>timestamp with time zone</c>) renvoie déjà de l'UTC ; une date sans fuseau
    /// est considérée comme UTC, une date locale est convertie.
    /// </summary>
    internal static DateTime EnUtc(DateTime date) => date.Kind switch
    {
        DateTimeKind.Utc => date,
        DateTimeKind.Local => date.ToUniversalTime(),
        _ => DateTime.SpecifyKind(date, DateTimeKind.Utc),
    };
}
