namespace ImmoSphere.Domain.Exceptions;

/// <summary>Règle de validation d'un signalement d'avis non respectée.</summary>
public enum RegleSignalementAvis
{
    MotifRequis,
    MotifInconnu,
    CommentaireTropLong,
}

/// <summary>Saisie invalide lors du signalement d'un avis (400).</summary>
public sealed class SignalementAvisInvalideException : Exception
{
    public RegleSignalementAvis Regle { get; }

    public SignalementAvisInvalideException(RegleSignalementAvis regle, string message)
        : base(message)
    {
        Regle = regle;
    }
}

/// <summary>L'avis visé n'existe pas, n'est pas visible publiquement ou ne concerne pas l'agence (404).</summary>
public sealed class AvisSignalementIntrouvableException : Exception
{
    public int AvisId { get; }

    public AvisSignalementIntrouvableException(int avisId)
        : base($"L'avis {avisId} est introuvable.")
    {
        AvisId = avisId;
    }
}

/// <summary>L'utilisateur a déjà signalé cet avis (409).</summary>
public sealed class AvisDejaSignaleException : Exception
{
    public int AvisId { get; }

    public AvisDejaSignaleException(int avisId)
        : base($"L'avis {avisId} a déjà été signalé par cet utilisateur.")
    {
        AvisId = avisId;
    }
}

/// <summary>L'auteur d'un avis ne peut pas signaler son propre avis (409).</summary>
public sealed class SignalementPropreAvisException : Exception
{
    public int AvisId { get; }

    public SignalementPropreAvisException(int avisId)
        : base($"Impossible de signaler son propre avis ({avisId}).")
    {
        AvisId = avisId;
    }
}
