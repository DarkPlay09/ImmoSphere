using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Connectivity;
using ImmoSphere.Infrastructure.Persistence.Entities;

namespace ImmoSphere.Infrastructure.Mappers;

public static class BienMapper
{
    public static Bien BienToDomain(BienEntity entity)
    {
        Bien result = new Bien();

        result.Id = entity.Id;
        result.Titre = entity.Titre ?? string.Empty;
        result.Description = entity.Description ?? string.Empty;

        result.Rue = entity.Rue ?? string.Empty;
        result.Numero = int.TryParse(entity.Numero, out int numero)
            ? numero
            : 0;
        result.CodePostal = int.TryParse(entity.CodePostal, out int codePostal)
            ? codePostal
            : 0;
        result.Localite = entity.Localite ?? string.Empty;
        result.Boite = entity.Boite ?? string.Empty;

        // ==========================================
        // CARACTÉRISTIQUES DU BIEN
        // ==========================================

        result.AnneeConstruction = entity.AnneeConstr ?? 0;
        result.ConsEnergie = entity.ConsEnergie is decimal consommationEnergie
            ? (double)consommationEnergie
            : null;
        result.NumPeb = entity.NumPeb ?? string.Empty;
        result.CheminPeb = entity.CheminPeb;
        result.Prix = (double)(entity.Prix ?? 0);
        result.Etage = entity.Etage ?? 0;

        // ==========================================
        // SURFACES
        // ==========================================

        result.SurfaceHab = (double)(entity.SurfaceHab ?? 0);
        result.SurfaceJard = (double)(entity.SurfaceJard ?? 0);
        result.SurfaceTerrain = (double)(entity.SurfaceTerrain ?? 0);
        result.SurfaceTerrasse = (double)(entity.SurfaceTerrasse ?? 0);

        // ==========================================
        // NOMBRE DE PIÈCES
        // ==========================================

        result.NbChambres = entity.NbChambres ?? 0;
        result.NbSdb = entity.NbSdb ?? 0;
        result.NbToilettes = entity.NbToilettes ?? 0;
        result.NbEtage = entity.NbEtage ?? 0;

        // ==========================================
        // ÉQUIPEMENTS
        // ==========================================

        result.Garage = entity.AGarage ?? false;
        result.Parking = entity.AParking ?? false;
        result.Jardin = entity.AJardin ?? false;
        result.Balcon = entity.ABalcon ?? false;
        result.Cave = entity.ACave ?? false;
        result.Grenier = entity.AGrenier ?? false;
        result.Ascenseur = entity.AAscenseur ?? false;
        result.Piscine = entity.APiscine ?? false;
        result.Cheminee = entity.ACheminee ?? false;
        result.Terrasse = entity.ATerrasse ?? false;


        result.StatutPublication = entity.StatutPublication;
        result.DatePublication = entity.DatePublication;
        result.AdresseConfidentielle =
            entity.EstAdresseConfidentielle ?? false;
        result.Position = result.AdresseConfidentielle
            ? null
            : PositionBien.DepuisCoordonnees(entity.AdresseLatitude, entity.AdresseLongitude);
        result.PositionApproximative = result.Position is null
            ? ReferentielCommunes.TrouverPosition(entity.CodeInsCommune, entity.Localite, entity.CodePostal)
            : null;
        result.Region = ReferentielCommunes.TrouverRegion(entity.CodeInsCommune, entity.Localite, entity.CodePostal);

        // ==========================================
        // TABLES DE RÉFÉRENCE
        // ==========================================

        result.TypeBien = entity.TypeBien?.Libelle ?? string.Empty;
        result.Peb = ClassePerformanceEnergetique.Calculer(
            result.Region,
            entity.ConsEnergie is decimal consommation ? (double)consommation : null,
            entity.PebBien?.Libelle,
            entity.CodePostal) ?? string.Empty;
        result.TypeTransaction = entity.TypeTransaction?.Libelle ?? string.Empty;
        result.Etat = entity.Etat?.Libelle ?? string.Empty;
        result.EtatVente = entity.EtatVente?.Libelle ?? EtatsCommerciauxBien.Disponible;
        result.TypeConfiguration = entity.TypeConfiguration?.Libelle ?? string.Empty;
        result.Province = entity.Province?.Libelle ?? string.Empty;
        result.TypeChauffage = entity.TypeChauffage?.Libelle ?? string.Empty;

        // ==========================================
        // VENDEUR
        // ==========================================

        result.EmailContact = entity.Annonceur?.IdentityUser?.Email;
        result.TelephoneContact = entity.Annonceur?.Telephone;
        result.Annonceur = AnnonceurToDomain(entity.Annonceur);

        result.Images = entity.Images
            .OrderBy(image => image.Ordre)
            .Select(image => new ImageBien(
                image.Chemin,
                image.Ordre,
                image.TexteAlternatif,
                image.EstRetoucheeParIa))
            .ToList();

        result.Vues360 = entity.Vues360
            .OrderBy(vue => vue.Ordre)
            .Select(vue => new Vue360Bien(
                vue.Libelle,
                vue.Chemin,
                vue.Ordre,
                vue.TexteAlternatif))
            .ToList();

        result.DocumentsAdditionnels = entity.DocumentsAdditionnels
            .OrderBy(document => document.Ordre)
            .Select(document => new DocumentAdditionnelBrouillon(
                document.Id,
                document.Nom,
                document.Chemin,
                document.TypeMime,
                document.TailleOctets,
                document.Ordre))
            .ToArray();

        result.CouvertureInternet = entity.CouverturesInternet
            .OrderBy(couverture => couverture.Operateur, StringComparer.Ordinal)
            .Select(couverture => new CouvertureInternetBien(
                IbptFixedInternetClient.Operators.FirstOrDefault(o => o.Code == couverture.Operateur).Name
                    ?? couverture.Operateur,
                couverture.TypeReseau,
                couverture.Technologie,
                couverture.DescendantMinMbps,
                couverture.DescendantMaxMbps,
                couverture.MontantMinMbps,
                couverture.MontantMaxMbps,
                couverture.VerifieLeUtc))
            .ToArray();

        // TODO : mapper RendezVousEntity vers RendezVous
        var allrdv = new List<RendezVous>();
        foreach (var rendezVous in entity.RendezVous)
        {
            RendezVous rdv = new RendezVous();
            rdv.Date = rendezVous.DateHeure;
            rdv.Statut = rendezVous.StatutRendezVous?.Libelle ?? string.Empty;
            allrdv.Add(rdv);
        }

        result.RendezVous = allrdv;

        // TODO : mapper DisponibiliteEntity vers Disponibilite
        var allDisponibilite = new List<Disponibilite>();
        foreach (var disponibilite in entity.Disponibilites)
        {
            Disponibilite disp = new Disponibilite();
            disp.Date = disponibilite.Date;
            disp.Time = disponibilite.Heure;
            disp.State = disponibilite.StatutDisponibilite?.Libelle ?? string.Empty;
            allDisponibilite.Add(disp);
        }

        result.Disponibilites = allDisponibilite;


        // result.Favoris = ...

        // TODO : compter les favoris
        result.nbFavori = entity.Favoris.Count;

        // TODO : mapper BienInformationAnnexeEntity
        var allInf = new List<InformationAnnexe>();
        foreach (var information in entity.InformationsAnnexes)
        {
            InformationAnnexe inf = new InformationAnnexe();
            inf.Information = information.InformationAnnexe.Libelle;
            allInf.Add(inf);
        }

        result.InformationAnnexes = allInf;

        return result;
    }

    /// <summary>Informations publiques du vendeur : nom abrégé, photo et agence. <c>null</c> si l'annonceur n'est pas chargé.</summary>
    internal static AnnonceurBien? AnnonceurToDomain(UtilisateurEntity? annonceur) =>
        annonceur is null
            ? null
            : new AnnonceurBien
            {
                NomAffiche = AvisMapper.NomAffiche(annonceur.Prenom, annonceur.Nom),
                PhotoProfil = string.IsNullOrWhiteSpace(annonceur.PhotoProfil) ? null : annonceur.PhotoProfil.Trim(),
                AgenceId = annonceur.Agence?.Id,
                NomAgence = annonceur.Agence?.Nom,
            };
}
