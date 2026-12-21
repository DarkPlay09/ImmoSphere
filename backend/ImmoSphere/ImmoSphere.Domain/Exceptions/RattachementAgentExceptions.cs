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
    NonGestionnaire,
}

/// <summary>L'agent ciblé appartient à une autre agence : accès interdit (403).</summary>
public class AgentAutreAgenceInterditException : Exception
{
    public AgentAutreAgenceInterditException()
        : base("Vous ne pouvez pas modifier le rôle d'un membre d'une autre agence.")
    {
    }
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
