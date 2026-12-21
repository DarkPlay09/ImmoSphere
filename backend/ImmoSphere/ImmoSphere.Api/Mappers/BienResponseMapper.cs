using ImmoSphere.Api.Dtos.Biens;
using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Api.Mappers;

public static class BienResponseMapper
{
    public static BienDetailResponseDto ToDetailResponseDto(Bien bien)
    {
        ArgumentNullException.ThrowIfNull(bien);

        AdressePublique adresse =
            bien.ObtenirAdressePublique();

        return new BienDetailResponseDto
        {
            Id = bien.Id,
            Titre = bien.Titre,
            Description = bien.Description,
            Prix = bien.Prix,
            CodePostal = adresse.CodePostal,
            Localite = adresse.Localite,
            Province = adresse.Province,
            Region = bien.Region,
            AdresseConfidentielle = adresse.EstConfidentielle,
            Position = ToPositionResponseDto(adresse.Position),
            PositionApproximative = adresse.Position is null ? ToPositionResponseDto(bien.PositionApproximative) : null,
            Rue = adresse.Rue,
            Numero = adresse.Numero,
            Boite = adresse.Boite,
            TypeBien = bien.TypeBien,
            TypeTransaction = bien.TypeTransaction,
            EtatCommercial =
                EtatsCommerciauxBien.Normaliser(bien.EtatVente),
            AutoriseVisites =
                EtatsCommerciauxBien.AutoriseVisites(bien.EtatVente),
            Peb = ClassePerformanceEnergetique.Calculer(
                bien.Region, bien.ConsEnergie, bien.Peb, bien.CodePostal.ToString()) ?? bien.Peb,
            Images = bien.Images
                .OrderBy(image => image.Ordre)
                .Select(image => new ImageBienResponseDto
                {
                    Url = image.Chemin,
                    Ordre = image.Ordre,
                    TexteAlternatif = image.TexteAlternatif,
                    EstRetoucheeParIa = image.EstRetoucheeParIa
                })
                .ToList(),
            Vues360 = bien.Vues360
                .OrderBy(vue => vue.Ordre)
                .Select(vue => new Vue360ResponseDto
                {
                    Libelle = vue.Libelle,
                    Url = vue.Chemin,
                    Ordre = vue.Ordre,
                    TexteAlternatif = vue.TexteAlternatif
                })
                .ToList(),
            DocumentsAdditionnels = bien.DocumentsAdditionnels
                .OrderBy(document => document.Ordre)
                .Select(document => new DocumentAdditionnelResponseDto(
                    document.Id,
                    document.Nom,
                    document.Chemin,
                    document.TypeMime,
                    document.TailleOctets,
                    document.Ordre))
                .ToArray(),
            CouvertureInternet = bien.CouvertureInternet
                .Select(couverture => new CouvertureInternetBienResponseDto(
                    couverture.Operateur,
                    couverture.TypeReseau,
                    couverture.Technologie,
                    couverture.DescendantMinMbps,
                    couverture.DescendantMaxMbps,
                    couverture.MontantMinMbps,
                    couverture.MontantMaxMbps,
                    couverture.VerifieLeUtc))
                .ToArray(),
            NombreFavoris = bien.nbFavori,
            InformationsAnnexes = bien.InformationAnnexes
                .Select(information => information.Information)
                .ToList(),
            Caracteristiques = new CaracteristiquesBienResponseDto
            {
                AnneeConstruction = bien.AnneeConstruction,
                ConsommationEnergie = bien.ConsEnergie,
                NumeroPeb = bien.NumPeb,
                Etat = bien.Etat,
                EtatVente = bien.EtatVente,
                TypeConfiguration = bien.TypeConfiguration,
                TypeChauffage = bien.TypeChauffage,
                SurfaceHabitable = bien.SurfaceHab,
                SurfaceTerrain = bien.SurfaceTerrain,
                SurfaceJardin = bien.SurfaceJard,
                SurfaceTerrasse = bien.SurfaceTerrasse,
                Etage = bien.Etage,
                NombreEtages = bien.NbEtage,
                NombreChambres = bien.NbChambres,
                NombreSallesDeBain = bien.NbSdb,
                NombreToilettes = bien.NbToilettes
            },
            Equipements = new EquipementsBienResponseDto
            {
                Garage = bien.Garage,
                Parking = bien.Parking,
                Jardin = bien.Jardin,
                Balcon = bien.Balcon,
                Cave = bien.Cave,
                Terrasse = bien.Terrasse,
                Grenier = bien.Grenier,
                Ascenseur = bien.Ascenseur,
                Piscine = bien.Piscine,
                Cheminee = bien.Cheminee
            },
            EmailContact = bien.EmailContact,
            TelephoneContact = bien.TelephoneContact,
            DocumentPeb = bien.CheminPeb,
            Vendeur = bien.Annonceur is { } annonceur
                ? new VendeurBienResponseDto
                {
                    Nom = annonceur.NomAffiche,
                    PhotoProfil = annonceur.PhotoProfil,
                    AgenceId = annonceur.AgenceId,
                    NomAgence = annonceur.NomAgence,
                }
                : null,
        };
    }

    public static RechercheBiensResponseDto ToSearchResponseDto(
        ResultatRechercheBiens resultat)
    {
        ArgumentNullException.ThrowIfNull(resultat);

        return new RechercheBiensResponseDto
        {
            Biens = resultat.Biens
                .Select(ToSearchItemResponseDto)
                .ToArray(),
            Total = resultat.Total,
            Page = resultat.Page,
            TaillePage = resultat.TaillePage
        };
    }

    public static BienRechercheItemResponseDto ToSearchItemResponseDto(
        BienRechercheResume bien)
    {
        return new BienRechercheItemResponseDto
        {
            Id = bien.Id,
            Titre = bien.Titre,
            Description = bien.Description,
            Prix = bien.Prix,
            CodePostal = bien.CodePostal,
            Localite = bien.Localite,
            Province = bien.Province,
            Region = bien.Region,
            AdresseConfidentielle = bien.AdresseConfidentielle,
            Position = bien.AdresseConfidentielle ? null : ToPositionResponseDto(bien.Position),
            PositionApproximative = bien.AdresseConfidentielle || bien.Position is null
                ? ToPositionResponseDto(bien.PositionApproximative)
                : null,
            TypeBien = bien.TypeBien,
            TypeTransaction = bien.TypeTransaction,
            EtatCommercial =
                EtatsCommerciauxBien.Normaliser(bien.EtatVente),
            AutoriseVisites =
                EtatsCommerciauxBien.AutoriseVisites(bien.EtatVente),
            Peb = ClassePerformanceEnergetique.Calculer(
                bien.Region,
                bien.ConsommationEnergie is decimal consommation ? (double)consommation : null,
                bien.Peb,
                bien.CodePostal),
            SurfaceHabitable = bien.SurfaceHabitable,
            SurfaceTerrain = bien.SurfaceTerrain,
            NombreChambres = bien.NombreChambres,
            NombreSallesDeBains = bien.NombreSallesDeBain,
            ImagePrincipale = bien.ImagePrincipale,
            NombrePhotos = bien.NombrePhotos
        };
    }

    private static PositionBienResponseDto? ToPositionResponseDto(PositionBien? position) =>
        position is null ? null : new(position.Latitude, position.Longitude);
}
