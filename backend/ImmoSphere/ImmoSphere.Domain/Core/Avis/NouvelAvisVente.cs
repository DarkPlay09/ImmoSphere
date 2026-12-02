namespace ImmoSphere.Domain.Core.Avis;

/// <summary>Avis validé, prêt à être enregistré : l'auteur est l'acheteur, l'utilisateur évalué le vendeur.</summary>
public record NouvelAvisVente(
    int VenteId,
    int AuteurId,
    int VendeurId,
    int Note,
    string Commentaire,
    DateTime DatePublication);
