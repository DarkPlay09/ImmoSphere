namespace ImmoSphere.Domain.Exceptions;

/// <summary>Paramètre de pagination des avis hors limites.</summary>
public enum ParametrePaginationAvis
{
    Page,
    TaillePage,
}

public class PaginationAvisInvalideException : Exception
{
    public ParametrePaginationAvis Parametre { get; }

    public PaginationAvisInvalideException(ParametrePaginationAvis parametre, string message)
        : base(message)
    {
        Parametre = parametre;
    }
}
