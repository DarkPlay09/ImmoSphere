namespace ImmoSphere.Domain.Exceptions;

/// <summary>Vente inconnue ou dont l'utilisateur n'est pas l'acheteur : les deux cas sont confondus volontairement.</summary>
public class VenteNotFoundException : Exception
{
    public int VenteId { get; }

    public VenteNotFoundException(int venteId)
        : base($"La vente {venteId} est introuvable.")
    {
        VenteId = venteId;
    }
}
