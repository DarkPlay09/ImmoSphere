namespace ImmoSphere.Domain.Exceptions;

/// <summary>
/// Aucun compte professionnel ne correspond, ou l'agent n'appartient pas à l'agence du gestionnaire.
/// Même refus dans tous les cas, pour ne jamais révéler l'existence d'un compte.
/// </summary>
public class AgentNotFoundException : Exception
{
    public AgentNotFoundException()
        : base("Aucun professionnel ne correspond.")
    {
    }
}

/// <summary>L'adresse e-mail cherchée est vide, trop longue ou invalide.</summary>
public class AgentEmailInvalideException : Exception
{
    public AgentEmailInvalideException()
        : base("L'adresse e-mail du professionnel est invalide.")
    {
    }
}

/// <summary>Raison pour laquelle l'équipe ne peut pas être modifiée.</summary>
public enum ConflitEquipeAgence
{
    DejaDansVotreAgence,
    DansUneAutreAgence,
    DernierGestionnaire,
    RetraitDeSoiMeme,
    AnnoncesEnCours,
    DejaGestionnaire,
}

/// <summary>Ajout ou retrait refusé par une règle de l'équipe (réponse 409).</summary>
public class ConflitEquipeAgenceException : Exception
{
    public ConflitEquipeAgence Conflit { get; }

    public ConflitEquipeAgenceException(ConflitEquipeAgence conflit, string message)
        : base(message)
    {
        Conflit = conflit;
    }
}
