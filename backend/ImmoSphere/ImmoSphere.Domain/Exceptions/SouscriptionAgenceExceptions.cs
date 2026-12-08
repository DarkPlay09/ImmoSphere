namespace ImmoSphere.Domain.Exceptions;

/// <summary>La formule demandée n'existe pas dans le catalogue.</summary>
public class FormuleIntrouvableException : Exception
{
    public FormuleIntrouvableException()
        : base("La formule d'abonnement demandée est introuvable.")
    {
    }
}

/// <summary>La formule n'a pas de prix ou de durée (ou la souscription pas de date de fin) : impossible de facturer une période.</summary>
public class FormuleNonSouscriptibleException : Exception
{
    public FormuleNonSouscriptibleException()
        : base("Cette formule ne peut pas être souscrite ni renouvelée en ligne.")
    {
    }
}

/// <summary>L'agence a déjà une souscription active qui couvre la date du jour.</summary>
public class AbonnementDejaActifException : Exception
{
    public AbonnementDejaActifException()
        : base("L'agence dispose déjà d'un abonnement actif.")
    {
    }
}

/// <summary>Le prestataire de paiement a refusé le paiement : rien n'a été modifié.</summary>
public class PaiementRefuseException : Exception
{
    public PaiementRefuseException()
        : base("Le paiement a été refusé.")
    {
    }
}

/// <summary>La souscription a changé entre sa lecture et sa prolongation (renouvellement ou résiliation simultanés).</summary>
public class SouscriptionModifieeException : Exception
{
    public SouscriptionModifieeException()
        : base("L'abonnement a été modifié entre-temps.")
    {
    }
}
