namespace ImmoSphere.Domain.Exceptions;

/// <summary>Le bien n'existe pas ou n'est pas publié (brouillon ou masqué).</summary>
public class BienNotFoundException : Exception
{
    public int BienId { get; }

    public BienNotFoundException(int bienId)
        : base($"Le bien avec l'identifiant {bienId} n'existe pas.")
    {
        BienId = bienId;
    }
}
