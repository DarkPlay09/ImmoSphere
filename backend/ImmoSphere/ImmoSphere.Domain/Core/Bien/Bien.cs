namespace ImmoSphere.Domain.Core.Bien;

public class Bien
{
    public int Id { get; set; }
    public string Titre { get; set; }
    public string Description { get; set; }
    public string Rue  { get; set; }
    public int Numero { get; set; }
    public int CodePostal { get; set; }
    public string Localite { get; set; }
    public int AnneeConstruction { get; set; }
    public double? ConsEnergie { get; set; }
    public string NumPeb { get; set; }
    public string? CheminPeb { get; set; }
    public double Prix { get; set; }
    public int Etage { get; set; }
    public string Boite { get; set; }
    public double SurfaceHab { get; set; }
    public double SurfaceJard { get; set; }
    public double SurfaceTerrain { get; set; }
    public double SurfaceTerrasse { get; set; }
    public int NbChambres { get; set; }
    public int NbSdb { get; set; }
    public int NbToilettes { get; set; }
    public int NbEtage { get; set; }
    public bool Garage { get; set; }
    public bool Parking { get; set; }
    public bool Jardin { get; set; }
    public bool Balcon { get; set; }
    public bool Cave { get; set; }
    public bool Terrasse { get; set; }
    public bool Grenier { get; set; }
    public bool Ascenseur { get; set; }
    public bool Piscine { get; set; }
    public bool Cheminee { get; set; }
    public StatutAnnonce StatutPublication { get; set; }
    public DateTime? DatePublication { get; set; }
    public bool AdresseConfidentielle { get; set; }
    public PositionBien? Position { get; set; }
    public PositionBien? PositionApproximative { get; set; }
    public string? Region { get; set; }
    public string TypeBien { get; set; }
    public string Peb { get; set; }
    public string TypeTransaction { get; set; }
    public string Etat { get; set; }
    public string EtatVente { get; set; }
    public string TypeConfiguration { get; set; }
    public string Province { get; set; }
    public string TypeChauffage { get; set; }

    public string? EmailContact { get; set; }
    public string? TelephoneContact { get; set; }
    public AnnonceurBien? Annonceur { get; set; }

    public IList<ImageBien> Images { get; set; } = new List<ImageBien>();
    public IList<Vue360Bien> Vues360 { get; set; } = new List<Vue360Bien>();
    public IReadOnlyList<DocumentAdditionnelBrouillon> DocumentsAdditionnels { get; set; } = [];
    public IReadOnlyList<CouvertureInternetBien> CouvertureInternet { get; set; } = [];
    public IList<RendezVous>  RendezVous { get; set; }
    public IList<Disponibilite>  Disponibilites { get; set; }
    // public IList<Favori>  Favoris { get; set; } A voir comment représenter ça, car many to many
    public int nbFavori { get; set; }
    public IList<InformationAnnexe>  InformationAnnexes { get; set; }

    /// <summary>Retourne l'adresse du bien en masquant les informations confidentielles.</summary>
    public AdressePublique ObtenirAdressePublique()
    {
        if (AdresseConfidentielle)
        {
            return new AdressePublique(
                EstConfidentielle: true,
                Rue: null,
                Numero: null,
                Boite: null,
                CodePostal: CodePostal,
                Localite: Localite,
                Province: Province
            );
        }

        return new AdressePublique(
            EstConfidentielle: false,
            Rue: Rue,
            Numero: Numero,
            Boite: Boite,
            CodePostal: CodePostal,
            Localite: Localite,
            Province: Province
        ) { Position = Position };
    }
}
