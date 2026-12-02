namespace ImmoSphere.Domain.Core.Avis;

/// <summary>Avis publié par l'acheteur sur le vendeur d'une vente (UC13).</summary>
public class AvisVente
{
    /// <summary>Longueur maximale du message (le cahier des charges n'en fixe pas, à valider par l'équipe).</summary>
    public const int CommentaireLongueurMax = 1000;

    public int Id { get; init; }

    /// <summary>Nombre d'étoiles, de <see cref="RepartitionNote.NoteMin"/> à <see cref="RepartitionNote.NoteMax"/>.</summary>
    public int Note { get; init; }

    public string Commentaire { get; init; } = string.Empty;

    /// <summary>Date de publication en UTC.</summary>
    public DateTime DatePublication { get; init; }
}
