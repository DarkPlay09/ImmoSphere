namespace ImmoSphere.Domain.Exceptions;

/// <summary>Aucun avis n'a été publié pour cette vente.</summary>
public class AvisNotFoundException : Exception
{
    public int VenteId { get; }

    public AvisNotFoundException(int venteId)
        : base($"Aucun avis n'existe pour la vente {venteId}.")
    {
        VenteId = venteId;
    }
}
