namespace ImmoSphere.Domain.Core.Bien;

public sealed record ResultatPropositionModification
(
    StatutPropositionModification Statut,
    DemandeModificationRendezVous? Demande = null);