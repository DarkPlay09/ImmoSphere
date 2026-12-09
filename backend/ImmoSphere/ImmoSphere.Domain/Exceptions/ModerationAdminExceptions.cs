using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Exceptions;

public enum RessourceModeration
{
    Utilisateur,
    Annonce,
    Avis,
}

/// <summary>Ressource ciblée par la modération introuvable (404).</summary>
public sealed class ModerationNotFoundException : Exception
{
    public RessourceModeration Ressource { get; }

    public ModerationNotFoundException(RessourceModeration ressource, string message)
        : base(message)
    {
        Ressource = ressource;
    }
}

public enum RegleModerationInvalide
{
    MotifObligatoire,
    MessageObligatoire,
    TexteTropLong,
    TypeSuspensionInvalide,
    DureeSuspensionInvalide,
    FiltreInvalide,
}

/// <summary>Entrée invalide pour une action ou requête de modération (400).</summary>
public sealed class ModerationValidationException : Exception
{
    public RegleModerationInvalide Regle { get; }

    public ModerationValidationException(RegleModerationInvalide regle, string message)
        : base(message)
    {
        Regle = regle;
    }
}

public enum ConflitModeration
{
    ModerationAdminInterdite,
    UtilisateurDejaSuspendu,
    UtilisateurNonSuspendu,
    AnnonceDejaRetiree,
    AvisDejaSupprime,
}

/// <summary>Conflit métier ou de concurrence lors d'une action de modération (409).</summary>
public sealed class ModerationConflitException : Exception
{
    public ConflitModeration Conflit { get; }
    public DecisionModeration? DecisionEnregistree { get; }

    public ModerationConflitException(
        ConflitModeration conflit,
        string message,
        DecisionModeration? decisionEnregistree = null)
        : base(message)
    {
        Conflit = conflit;
        DecisionEnregistree = decisionEnregistree;
    }
}
