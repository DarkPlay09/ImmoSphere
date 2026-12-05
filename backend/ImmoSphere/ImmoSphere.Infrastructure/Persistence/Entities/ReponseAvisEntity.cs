namespace ImmoSphere.Infrastructure.Persistence.Entities;

/// <summary>Réponse officielle publiée par un gestionnaire d'agence sous un avis client (UC23).</summary>
public class ReponseAvisEntity
{
    public int Id { get; set; }

    public int AvisId { get; set; }
    public AvisEntity Avis { get; set; } = null!;

    /// <summary>Gestionnaire ayant rédigé ou modifié la réponse ; non exposé publiquement.</summary>
    public int? AuteurId { get; set; }
    public UtilisateurEntity? Auteur { get; set; }

    public string Texte { get; set; } = string.Empty;

    /// <summary>Date de publication initiale en UTC, posée par le serveur.</summary>
    public DateTime DatePublication { get; set; }

    /// <summary>Date de dernière modification en UTC ; <c>null</c> si jamais modifiée.</summary>
    public DateTime? DateModification { get; set; }
}
