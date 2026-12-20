namespace ImmoSphere.Domain.Core.Avis;

/// <summary>Avis reçu par un agent d'une agence, tel qu'il est affiché (UC9).</summary>
public class AvisAgence
{
    public int Id { get; init; }

    /// <summary>« Prénom + initiale du nom » (« Marie D. ») : jamais d'e-mail ni d'identifiant.</summary>
    public string NomAuteur { get; init; } = string.Empty;

    /// <summary>Nombre d'étoiles, de <see cref="RepartitionNote.NoteMin"/> à <see cref="RepartitionNote.NoteMax"/>.</summary>
    public int Note { get; init; }

    public string Commentaire { get; init; } = string.Empty;

    /// <summary>Date de publication en UTC.</summary>
    public DateTime DatePublication { get; init; }

    /// <summary>Réponse officielle éventuelle du professionnel évalué.</summary>
    public ReponseAvis? Reponse { get; init; }
}
