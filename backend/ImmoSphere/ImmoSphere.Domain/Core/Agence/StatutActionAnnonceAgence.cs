namespace ImmoSphere.Domain.Core.Agence;

/// <summary>Résultat d'une réattribution d'annonce à un autre agent actif de l'agence (KAN-437).</summary>
public enum StatutReattributionAnnonceAgence
{
    Reattribuee,
    AnnonceIntrouvable,
    AgentHorsAgence,
    AgentInactif
}

/// <summary>Résultat de l'annulation de la vente d'un bien vendu de l'agence (KAN-436).</summary>
public enum StatutAnnulationVenteAgence
{
    Annulee,
    AnnonceIntrouvable,
    BienNonVendu,
    EtatReferenceIntrouvable
}
