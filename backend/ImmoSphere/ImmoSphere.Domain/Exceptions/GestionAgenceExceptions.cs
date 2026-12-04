namespace ImmoSphere.Domain.Exceptions;

/// <summary>L'utilisateur connecté n'a pas le rôle d'agent gestionnaire.</summary>
public class AgenceManagerRequiredException : Exception
{
    public AgenceManagerRequiredException()
        : base("L'espace de gestion est réservé à l'agent gestionnaire de l'agence.")
    {
    }
}

/// <summary>L'agent gestionnaire n'est rattaché à aucune agence.</summary>
public class AgenceNonRattacheeException : Exception
{
    public AgenceNonRattacheeException()
        : base("Aucune agence n'est rattachée à l'utilisateur connecté.")
    {
    }
}

/// <summary>Règle de saisie du profil d'agence non respectée.</summary>
public enum RegleProfilAgence
{
    NomRequis,
    NomTropLong,
    TexteTropLong,
    DescriptionTropLongue,
    CodePostalInvalide,
    TelephoneInvalide,
    EmailInvalide,
    SiteWebInvalide,
    AnneeFondationInvalide,
    ValeurInconnue,
    ListeTropLongue,
    LogoInvalide,
    LogoTropVolumineux,
}

public class ProfilAgenceInvalideException : Exception
{
    public RegleProfilAgence Regle { get; }

    public ProfilAgenceInvalideException(RegleProfilAgence regle, string message)
        : base(message)
    {
        Regle = regle;
    }
}
