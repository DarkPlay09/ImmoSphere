using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Exceptions;

public sealed class CreationAgenceImpossibleException()
    : Exception("Vérifiez le compte de l’agent, son rattachement et la disponibilité du numéro BCE.");

/// <summary>Ressources gérées par l'administrateur hors modération (UC 36, 38, 39).</summary>
public enum RessourceContenuAdmin
{
    DemandePro,
    Justificatif,
    QuestionFaq,
}

/// <summary>Ressource introuvable (404).</summary>
public sealed class ContenuAdminIntrouvableException : Exception
{
    public RessourceContenuAdmin Ressource { get; }

    public ContenuAdminIntrouvableException(RessourceContenuAdmin ressource, string message)
        : base(message)
    {
        Ressource = ressource;
    }
}

/// <summary>Règles de saisie des demandes, de la FAQ et des conditions d'utilisation (400).</summary>
public enum RegleContenuAdmin
{
    FiltreInvalide,
    MotifRefusObligatoire,
    TexteTropLong,
    QuestionObligatoire,
    ReponseObligatoire,
    TraductionIncomplete,
    CategorieInconnue,
    ConditionsTexteObligatoire,
}

public sealed class ContenuAdminInvalideException : Exception
{
    public RegleContenuAdmin Regle { get; }

    public ContenuAdminInvalideException(RegleContenuAdmin regle, string message)
        : base(message)
    {
        Regle = regle;
    }
}

/// <summary>Demande déjà traitée par un administrateur (409, avec la décision enregistrée).</summary>
public sealed class DemandeProDejaTraiteeException : Exception
{
    public DecisionDemandePro? DecisionEnregistree { get; }

    public DemandeProDejaTraiteeException(DecisionDemandePro? decisionEnregistree)
        : base("Cette demande a déjà été traitée.")
    {
        DecisionEnregistree = decisionEnregistree;
    }
}

/// <summary>Aucun brouillon des conditions d'utilisation à publier, par exemple déjà publié par un autre administrateur (409).</summary>
public sealed class BrouillonConditionsAbsentException : Exception
{
    public BrouillonConditionsAbsentException()
        : base("Aucun brouillon des conditions d'utilisation à publier.")
    {
    }
}
