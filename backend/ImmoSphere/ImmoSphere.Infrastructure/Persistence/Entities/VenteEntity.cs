namespace ImmoSphere.Infrastructure.Persistence.Entities;

/// <summary>
/// Vente d'un bien à un acheteur (UC13). Aucune collection inverse n'est ajoutée sur <see cref="BienEntity"/>
/// ni sur <see cref="UtilisateurEntity"/> : la vente se lit toujours à partir d'elle-même.
/// </summary>
public class VenteEntity
{
    public int Id { get; set; }

    /// <summary>Date de la vente, toujours en UTC.</summary>
    public DateTime DateVente { get; set; }

    public int BienId { get; set; }
    public BienEntity Bien { get; set; } = null!;

    public int AcheteurId { get; set; }
    public UtilisateurEntity Acheteur { get; set; } = null!;

    public int VendeurId { get; set; }
    public UtilisateurEntity Vendeur { get; set; } = null!;
}
