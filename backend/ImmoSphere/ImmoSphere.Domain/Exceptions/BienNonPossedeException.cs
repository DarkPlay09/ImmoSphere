namespace ImmoSphere.Domain.Exceptions;

/// <summary>L'utilisateur tente d'agir sur une annonce qui ne lui appartient pas et dont il n'est pas gestionnaire d'agence.</summary>
public sealed class BienNonPossedeException : Exception
{
    public BienNonPossedeException()
        : base("Vous n'êtes pas autorisé à agir sur cette annonce.")
    {
    }
}
