namespace ImmoSphere.Domain.Core.Agence;

/// <summary>Résultat renvoyé par la passerelle de paiement.</summary>
public enum ResultatPaiement
{
    Confirme,
    Refuse,
}

/// <summary>
/// Issue demandée par le client pour un paiement simulé (démonstration du scénario 6a).
/// Seule une passerelle simulée et configurée pour cela tient compte de <see cref="Refus"/>.
/// </summary>
public enum SimulationPaiement
{
    Acceptation,
    Refus,
}

/// <summary>
/// Demande de paiement d'une souscription ou d'un renouvellement : montant en euros et référence technique
/// (agence, formule, opération). Aucune donnée bancaire n'est transmise ni conservée.
/// </summary>
public sealed record DemandePaiement(decimal Montant, string Reference, SimulationPaiement Simulation)
{
    public CheckoutAbonnement? Checkout { get; init; }
}

/// <summary>Souscription à créer pour l'agence au nom du gestionnaire connecté.</summary>
public sealed record NouvelleSouscription(
    int AgenceId,
    string IdentityUserId,
    int FormuleId,
    DateOnly DateDebut,
    DateOnly DateFin);

/// <summary>Souscription active de l'agence avec sa formule, telle qu'elle est prolongée par un renouvellement.</summary>
public sealed record SouscriptionARenouveler(int Id, FormuleAbonnement Formule, DateOnly? DateFin);
