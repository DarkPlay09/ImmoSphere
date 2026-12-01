namespace ImmoSphere.Domain.Core.Avis;

/// <summary>Vente vue par son acheteur : les parties et l'avis déjà publié, s'il existe.</summary>
public record VenteAchetee(int Id, int AcheteurId, int VendeurId, int? AvisId);
