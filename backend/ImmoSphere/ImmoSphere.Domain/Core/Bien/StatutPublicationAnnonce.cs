namespace ImmoSphere.Domain.Core.Bien;

public enum StatutPublicationAnnonce
{
    Publiee,
    Introuvable,
    Interdit,
    Incomplete,
    EtatInvalide,
    RetireeParModeration,

    /// <summary>La limite d'annonces publiées de l'abonnement (ou du particulier) est atteinte ou dépassée.</summary>
    QuotaAtteint
}
