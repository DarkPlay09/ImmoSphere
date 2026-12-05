using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Infrastructure.Persistence.Entities;

/// <summary>
/// Signalement d'un avis client (US 9.3 et US 23.2), stocké en attente de modération (UC 34).
/// </summary>
public class SignalementAvisEntity
{
    public int Id { get; set; }

    public int AvisId { get; set; }
    public AvisEntity Avis { get; set; } = null!;

    /// <summary>Utilisateur ayant effectué le signalement ; jamais exposé à l'auteur de l'avis ni au public.</summary>
    public int AuteurId { get; set; }
    public UtilisateurEntity Auteur { get; set; } = null!;

    /// <summary>Code stable du motif prédéfini (voir <see cref="ReferentielSignalementAvis"/>).</summary>
    public string Motif { get; set; } = string.Empty;

    /// <summary>Commentaire facultatif (500 caractères au plus), nettoyé.</summary>
    public string? Commentaire { get; set; }

    /// <summary>Date du signalement en UTC, posée par le serveur.</summary>
    public DateTime DateSignalement { get; set; }

    /// <summary>État de traitement par la modération (initialement <c>EN_ATTENTE</c>).</summary>
    public string Statut { get; set; } = ReferentielSignalementAvis.StatutEnAttente;
}
