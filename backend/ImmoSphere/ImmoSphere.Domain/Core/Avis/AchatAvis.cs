namespace ImmoSphere.Domain.Core.Avis;

/// <summary>Bien acheté par l'utilisateur, avec l'avis qu'il a publié sur le vendeur s'il existe (UC13).</summary>
public class AchatAvis
{
    public int VenteId { get; init; }

    /// <summary>Date de la vente en UTC.</summary>
    public DateTime DateVente { get; init; }

    public BienAchete Bien { get; init; } = new();

    /// <summary>« Prénom + initiale du nom » du vendeur : jamais d'e-mail ni d'identifiant.</summary>
    public string NomVendeur { get; init; } = string.Empty;

    /// <summary><c>null</c> tant que l'acheteur n'a pas publié d'avis pour cette vente.</summary>
    public AvisVente? Avis { get; init; }
}

/// <summary>Ce que la vignette d'un achat affiche du bien.</summary>
public class BienAchete
{
    public int Id { get; init; }
    public string Titre { get; init; } = string.Empty;
    public string? Ville { get; init; }
    public string? ImageUrl { get; init; }
}
