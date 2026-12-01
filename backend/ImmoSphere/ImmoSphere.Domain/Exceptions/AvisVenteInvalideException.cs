namespace ImmoSphere.Domain.Exceptions;

/// <summary>Règle de saisie d'un avis non respectée.</summary>
public enum RegleAvisVente
{
    CommentaireRequis,
    CommentaireTropLong,
    NoteInvalide,
}

public class AvisVenteInvalideException : Exception
{
    public RegleAvisVente Regle { get; }

    public AvisVenteInvalideException(RegleAvisVente regle, string message)
        : base(message)
    {
        Regle = regle;
    }
}
