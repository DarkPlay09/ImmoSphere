namespace ImmoSphere.Domain.Core.Bien;

public sealed record ConsultationModificationsRendezVous(
    int UtilisateurId,
    DateTime MaintenantUtc,
    IReadOnlyList<DemandeModificationRendezVous> Demandes);