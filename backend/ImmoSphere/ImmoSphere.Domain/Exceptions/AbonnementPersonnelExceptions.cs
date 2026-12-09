namespace ImmoSphere.Domain.Exceptions;

/// <summary>Un membre d'agence doit passer par l'abonnement de son agence et non par un abonnement particulier.</summary>
public sealed class AbonnementPersonnelReserveAuxParticuliersException : Exception
{
    public AbonnementPersonnelReserveAuxParticuliersException()
        : base("L'abonnement personnel est réservé aux propriétaires particuliers sans agence.")
    {
    }
}

/// <summary>Le compte métier associé à l'utilisateur connecté est introuvable.</summary>
public sealed class CompteUtilisateurIntrouvableException : Exception
{
    public CompteUtilisateurIntrouvableException()
        : base("Compte utilisateur introuvable.")
    {
    }
}
