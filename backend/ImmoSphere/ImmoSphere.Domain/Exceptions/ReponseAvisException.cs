namespace ImmoSphere.Domain.Exceptions;

/// <summary>Règles de validation du texte d'une réponse officielle à un avis (UC23).</summary>
public enum RegleReponseAvis
{
    TexteRequis,
    TexteTropLong,
}

/// <summary>Texte de réponse absent ou dépassant la limite autorisée (UC23).</summary>
public sealed class ReponseAvisInvalideException : Exception
{
    public RegleReponseAvis Regle { get; }

    public ReponseAvisInvalideException(RegleReponseAvis regle, string message) : base(message)
    {
        Regle = regle;
    }
}

/// <summary>Avis introuvable, supprimé ou n'appartenant pas à l'agence du gestionnaire (UC23).</summary>
public sealed class AvisAgenceIntrouvableException : Exception
{
    public int AvisId { get; }

    public AvisAgenceIntrouvableException(int avisId)
        : base($"L'avis {avisId} est introuvable pour cette agence.")
    {
        AvisId = avisId;
    }
}

/// <summary>L'avis de l'agence ne possède pas encore de réponse à modifier (UC23).</summary>
public sealed class ReponseAvisIntrouvableException : Exception
{
    public int AvisId { get; }

    public ReponseAvisIntrouvableException(int avisId)
        : base($"Aucune réponse n'existe encore pour l'avis {avisId}.")
    {
        AvisId = avisId;
    }
}

/// <summary>Une réponse officielle existe déjà pour cet avis : une seule réponse par avis est autorisée (UC23).</summary>
public sealed class AvisDejaReponduException : Exception
{
    public int AvisId { get; }

    public AvisDejaReponduException(int avisId)
        : base($"L'avis {avisId} possède déjà une réponse officielle.")
    {
        AvisId = avisId;
    }
}
