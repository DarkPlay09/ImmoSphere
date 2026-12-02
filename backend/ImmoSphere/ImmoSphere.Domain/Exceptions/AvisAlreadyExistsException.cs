namespace ImmoSphere.Domain.Exceptions;

/// <summary>Un avis a déjà été publié pour cette vente (un seul avis par vente).</summary>
public class AvisAlreadyExistsException : Exception
{
    public int VenteId { get; }

    public AvisAlreadyExistsException(int venteId)
        : base($"Un avis a déjà été publié pour la vente {venteId}.")
    {
        VenteId = venteId;
    }
}
