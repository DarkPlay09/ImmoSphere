using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence.Seeders;

/// <summary>
/// Données de démonstration pour l'environnement Development uniquement.
/// Le schéma doit déjà être à jour (migrations appliquées).
/// N'insère aucun utilisateur ni mot de passe : l'authentification utilise Identity.
/// </summary>
public static class DatabaseSeeder
{
    public static async Task SeedProvincesAsync(ApplicationDbContext db)
    {
        await SeedLookupAsync(db.Provinces, x => x.Libelle, s => new ProvinceEntity { Libelle = s },
            "Liège", "Namur", "Hainaut", "Brabant wallon", "Luxembourg", "Flandre-Orientale",
            "Flandre-Occidentale", "Anvers", "Limbourg", "Brabant flamand", "Bruxelles-Capitale");
        await db.SaveChangesAsync();
    }

    public static async Task SeedNotaryAssociationStatusesAsync(ApplicationDbContext db)
    {
        var statuses = new[]
        {
            new NotaryAssociationStatusEntity { Id = NotaryAssociationStatuses.Pending, Libelle = "Demandé" },
            new NotaryAssociationStatusEntity { Id = NotaryAssociationStatuses.Accepted, Libelle = "Accepté" },
            new NotaryAssociationStatusEntity { Id = NotaryAssociationStatuses.Refused, Libelle = "Refusé" },
            new NotaryAssociationStatusEntity { Id = NotaryAssociationStatuses.Expired, Libelle = "Expiré" }
        };

        foreach (var status in statuses)
            if (!await db.NotaryAssociationStatuses.AnyAsync(x => x.Id == status.Id))
                db.NotaryAssociationStatuses.Add(status);

        await db.SaveChangesAsync();
    }

    public static async Task SeedAsync(ApplicationDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        // 1) Tables de référence. Ajout de chaque libellé manquant, même si
        // la table contient déjà des enregistrements d'une exécution précédente.
        await SeedLookupAsync(db.TypesBien, x => x.Libelle, s => new TypeBienEntity { Libelle = s },
            "Maison", "Appartement", "Studio", "Villa", "Terrain", "Commerce / Bureau");
        await SeedLookupAsync(db.TypesTransaction, x => x.Libelle, s => new TypeTransactionEntity { Libelle = s },
            "Vente", "Location", "Viager");
        await SeedLookupAsync(db.PebBiens, x => x.Libelle, s => new PebBienEntity { Libelle = s },
            "A++", "A+", "A", "A-", "B+", "B", "B-", "C+", "C", "C-",
            "D+", "D", "D-", "E+", "E", "E-", "F", "G");
        await SeedLookupAsync(db.Etats, x => x.Libelle, s => new EtatEntity { Libelle = s },
            "Neuf", "Bon état", "À rafraîchir", "À rénover");
        await SeedLookupAsync(db.EtatsVente, x => x.Libelle, s => new EtatVenteEntity { Libelle = s }, 
            EtatsCommerciauxBien.Disponible, EtatsCommerciauxBien.SousOption, EtatsCommerciauxBien.Vendu, EtatsCommerciauxBien.Loue,
            "À vendre", "À louer", "Archivé");
        await SeedLookupAsync(db.StatutsRendezVous, x => x.Libelle, s => new StatutRendezVousEntity { Libelle = s },
            "Proposé", "Accepté", "Refusé", "Annulé");
        await SeedLookupAsync(db.StatutsDisponibilite, x => x.Libelle, s => new StatutDisponibiliteEntity { Libelle = s },
            StatutsDisponibilite.Libre, StatutsDisponibilite.Reserve, StatutsDisponibilite.Retire);
        await SeedLookupAsync(db.StatutsSouscription, x => x.Libelle, s => new StatutSouscriptionEntity { Libelle = s },
            "Actif", "Expiré", "Annulé");
        await SeedProvincesAsync(db);
        await SeedNotaryAssociationStatusesAsync(db);
        await SeedLookupAsync(db.TypesChauffage, x => x.Libelle, s => new TypeChauffageEntity { Libelle = s },
            "Gaz", "Mazout", "Électrique", "Pompe à chaleur", "Bois / pellets");
        await SeedLookupAsync(db.TypesConfiguration, x => x.Libelle, s => new TypeConfigurationEntity { Libelle = s },
            "2 façades", "3 façades", "4 façades", "Autre configuration");
        await SeedLookupAsync(db.InformationsAnnexes, x => x.Libelle, s => new InformationAnnexeEntity { Libelle = s },
            "Prix négociable", "Frais à charge de l'acquéreur", "Revenu cadastral disponible", "Charges mensuelles");
        await db.SaveChangesAsync();

        // 2) Agences + FAQ + spécifications + abonnements (sans utilisateur fictif).
        var agencesDemo = new[]
        {
            new AgenceEntity
            {
                Nom = "Immo Meuse (démo)", Description = "Agence immobilière fictive de démonstration.",
                Localite = "Liège", Rue = "Rue des Guillemins", Numero = "24",
                CodePostal = "4000", Mail = "liege@example.test", NumeroTel = "000000000"
            },
            new AgenceEntity
            {
                Nom = "Habitat Mosan (démo)", Description = "Agence immobilière fictive de démonstration.",
                Localite = "Namur", Rue = "Rue de Fer", Numero = "18",
                CodePostal = "5000", Mail = "namur@example.test", NumeroTel = "000000000"
            },
            new AgenceEntity
            {
                Nom = "Clés & Quartiers (démo)", Description = "Agence immobilière fictive de démonstration.",
                Localite = "Mons", Rue = "Rue de Nimy", Numero = "31",
                CodePostal = "7000", Mail = "mons@example.test", NumeroTel = "000000000"
            },
            new AgenceEntity
            {
                Nom = "Immo Gingelom (démo)",
                Description = "Agence immobilière fictive de démonstration.",
                Localite = "Gingelom",
                Rue = "Rue de la Station",
                Numero = "10",
                CodePostal = "3890",
                Mail = "gingelom@example.test",
                NumeroTel = "000000000"
            }
        };
        foreach (var agence in agencesDemo)
            if (!await db.Agences.AnyAsync(x => x.Nom == agence.Nom)) db.Agences.Add(agence);

        await FaqSeeder.SeedDemoFaqsAsync(db);

        var specsDemo = new[]
        {
            new SpecificationEntity { Titre = "Proximité des transports", Description = "Arrêt de transport en commun à proximité." },
            new SpecificationEntity { Titre = "Isolation renforcée", Description = "Isolation thermique améliorée." },
            new SpecificationEntity { Titre = "Espace extérieur", Description = "Jardin, balcon ou terrasse." }
        };
        foreach (var spec in specsDemo)
            if (!await db.Specifications.AnyAsync(x => x.Titre == spec.Titre)) db.Specifications.Add(spec);

        // Conserve les tarifs déjà configurés lors des réinitialisations de démonstration.
        if (!await db.Abonnements.AnyAsync(x => x.Nom == RegleAbonnementAgence.NomFormulePlus))
        {
            db.Abonnements.Add(new AbonnementEntity
            {
                Nom = RegleAbonnementAgence.NomFormulePlus,
                Prix = RegleAbonnementAgence.PrixFormulePlus,
                Duree = RegleAbonnementAgence.DureeJoursFormulePremium,
            });
        }
        var formulePremium = await db.Abonnements
            .FirstOrDefaultAsync(x => x.Nom == RegleAbonnementAgence.NomFormulePremium);
        if (formulePremium is null)
        {
            db.Abonnements.Add(new AbonnementEntity
            {
                Nom = RegleAbonnementAgence.NomFormulePremium,
                Prix = RegleAbonnementAgence.PrixFormulePremium,
                Duree = RegleAbonnementAgence.DureeJoursFormulePremium,
            });
        }

        await db.SaveChangesAsync();

        var proprietaireDemo = await db.Utilisateurs.SingleAsync(
            u => u.IdentityUser.Email == IdentitySeeder.EmailProprietaireDemo);
        var agentDemo = await db.Utilisateurs.SingleAsync(
            u => u.IdentityUser.Email == IdentitySeeder.EmailAgentDemo);

        var agenceAgentDemo = await db.Agences.SingleAsync(
            a => a.Nom == "Immo Meuse (démo)");
        if (agentDemo.AgenceId is null)
        {
            agentDemo.AgenceId = agenceAgentDemo.Id;
            await db.SaveChangesAsync();
        }

        // Équipe de l'agence de démonstration (UC26) : les agents immobiliers rejoignent l'agence du gestionnaire.
        var equipeDemo = await db.Utilisateurs
            .Where(u => IdentitySeeder.EmailsEquipeAgentDemo.Contains(u.IdentityUser.Email!) && u.AgenceId == null)
            .ToListAsync();
        equipeDemo.ForEach(agent => agent.AgenceId = agenceAgentDemo.Id);
        await db.SaveChangesAsync();

        // Abonnement de l'agence de démonstration (UC26, US 26.7) : souscription active du gestionnaire.
        if (!await db.Souscriptions.AnyAsync(s => s.UtilisateurId == agentDemo.Id))
        {
            var premium = await db.Abonnements.SingleAsync(a => a.Nom == RegleAbonnementAgence.NomFormulePremium);
            var (debut, fin) = SouscriptionDemoSeed.Periode(DateOnly.FromDateTime(DateTime.UtcNow), premium.Duree!.Value);
            db.Souscriptions.Add(new SouscriptionEntity
            {
                UtilisateurId = agentDemo.Id,
                Abonnement = premium,
                StatutSouscription = await db.StatutsSouscription.SingleAsync(s => s.Libelle == "Actif"),
                DateDebut = debut,
                DateFin = fin,
            });
            await db.SaveChangesAsync();
        }

        // 3) Charger les références existantes et associer chaque bien.
        // Navigation plutôt qu'IDs codés en dur : fonctionne quelle que soit
        // la séquence des identifiants PostgreSQL.
        var typesBien = (await db.TypesBien.ToListAsync()).ToDictionary(x => x.Libelle, StringComparer.OrdinalIgnoreCase);
        var typesTransactions = (await db.TypesTransaction.ToListAsync()).ToDictionary(x => x.Libelle, StringComparer.OrdinalIgnoreCase);
        var pebs = (await db.PebBiens.ToListAsync()).ToDictionary(x => x.Libelle, StringComparer.OrdinalIgnoreCase);
        var etats = (await db.Etats.ToListAsync()).ToDictionary(x => x.Libelle, StringComparer.OrdinalIgnoreCase);
        var etatsVente = (await db.EtatsVente.ToListAsync()).ToDictionary(x => x.Libelle, StringComparer.OrdinalIgnoreCase);
        var provinces = (await db.Provinces.ToListAsync()).ToDictionary(x => x.Libelle, StringComparer.OrdinalIgnoreCase);
        var configurations = (await db.TypesConfiguration.ToListAsync()).ToDictionary(x => x.Libelle, StringComparer.OrdinalIgnoreCase);
        var chauffages = (await db.TypesChauffage.ToListAsync()).ToDictionary(x => x.Libelle, StringComparer.OrdinalIgnoreCase);

        var biensDemo = new List<BienEntity>
        {
            new BienEntity
            {
                TypeBien = typesBien["Maison"],
                TypeTransaction = typesTransactions["Vente"],
                PebBien = pebs["C"],
                Etat = etats["Bon état"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Liège"],
                TypeConfiguration = configurations["2 façades"],
                TypeChauffage = chauffages["Gaz"],

                Titre = "Maison 3 chambres avec jardin à Liège (démo)",
                Description = "Maison familiale lumineuse, séjour ouvert, terrasse et jardin.",
                Rue = "Rue des Vennes", Numero = "42", CodePostal = "4020", Localite = "Liège",
                Prix = 289000m, SurfaceHab = 145m, SurfaceTerrain = 310m, SurfaceJard = 180m,
                SurfaceTerrasse = 22m, NbChambres = 3, NbSdb = 1, NbToilettes = 2,
                AnneeConstr = 1998, AGarage = true, AParking = true, AJardin = true,
                ATerrasse = true, ACave = true, StatutPublication = StatutAnnonce.Publiee,
                EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Appartement"],
                TypeTransaction = typesTransactions["Vente"],
                PebBien = pebs["B"],
                Etat = etats["Bon état"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Liège"],
                TypeChauffage = chauffages["Gaz"],

                Titre = "Appartement 2 chambres à Liège-Centre (démo)",
                Description = "Appartement proche des commerces, balcon et ascenseur.",
                Rue = "Boulevard d'Avroy", Numero = "85", Boite = "12",
                CodePostal = "4000", Localite = "Liège",
                Prix = 219000m, SurfaceHab = 88m, Etage = 3, NbEtage = 1, NbChambres = 2,
                NbSdb = 1, NbToilettes = 1, ABalcon = true, AAscenseur = true,
                StatutPublication = StatutAnnonce.Publiee, EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Studio"],
                TypeTransaction = typesTransactions["Location"],
                PebBien = pebs["D"],
                Etat = etats["Bon état"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Liège"],
                TypeChauffage = chauffages["Électrique"],

                Titre = "Studio à louer près de l'université (démo)",
                Description = "Studio meublable, idéal pour étudiant. Loyer mensuel hors charges.",
                Rue = "Rue Saint-Gilles", Numero = "114", Boite = "3",
                CodePostal = "4000", Localite = "Liège",
                Prix = 590m, SurfaceHab = 32m, Etage = 1, NbChambres = 0,
                NbSdb = 1, NbToilettes = 1, StatutPublication = StatutAnnonce.Publiee,
                EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Villa"],
                TypeTransaction = typesTransactions["Vente"],
                PebBien = pebs["B"],
                Etat = etats["Bon état"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Liège"],
                TypeConfiguration = configurations["4 façades"],
                TypeChauffage = chauffages["Pompe à chaleur"],

                Titre = "Villa 4 façades à Spa (démo)",
                Description = "Villa spacieuse avec grand terrain, piscine et garage.",
                Rue = "Avenue Reine Astrid", Numero = "63", CodePostal = "4900", Localite = "Spa",
                Prix = 595000m, SurfaceHab = 245m, SurfaceTerrain = 1100m,
                SurfaceJard = 780m, SurfaceTerrasse = 65m, NbChambres = 4, NbSdb = 2,
                NbToilettes = 3, APiscine = true, AGarage = true, AParking = true,
                AJardin = true, ATerrasse = true, ACheminee = true,
                StatutPublication = StatutAnnonce.Publiee, EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Maison"],
                TypeTransaction = typesTransactions["Vente"],
                PebBien = pebs["A"],
                Etat = etats["Bon état"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Flandre-Orientale"],
                TypeConfiguration = configurations["4 façades"],
                TypeChauffage = chauffages["Pompe à chaleur"],

                Titre = "Maison de standing avec piscine à Geraardsbergen (démo)",
                Description = "Maison quatre façades spacieuse et lumineuse avec cuisine ouverte, vaste séjour, sept chambres, quatre salles de bains, terrasse et piscine. Le chauffage par pompe à chaleur, le PEB A et les généreux espaces extérieurs en font un bien familial confortable et économe en énergie.",
                Rue = "Koppenhollestraat", Numero = "37",
                CodePostal = "9500", Localite = "Geraardsbergen",
                Prix = 1095000m, SurfaceHab = 429m, SurfaceTerrain = 2468m,
                SurfaceJard = 2020m, SurfaceTerrasse = 180m, NbChambres = 7,
                NbSdb = 4, NbToilettes = 6, NbEtage = 2, AnneeConstr = 2018,
                ConsEnergie = 100m, NumPeb = "20260306-0003815052-RES-3",
                AParking = true, AJardin = true, ATerrasse = true, ACave = true,
                AGrenier = true, APiscine = true, ACheminee = true,
                StatutPublication = StatutAnnonce.Publiee, EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Villa"],
                TypeTransaction = typesTransactions["Vente"],
                PebBien = pebs["C"],
                Etat = etats["Bon état"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Liège"],
                TypeConfiguration = configurations["4 façades"],
                TypeChauffage = chauffages["Gaz"],

                Titre = "Villa de prestige au bord de l’eau à Liège (démo)",
                Description = "Villa quatre façades de prestige organisée sur trois niveaux et un sous-sol aménagé, avec vue sur l’eau. Elle comprend quatre chambres disposant chacune de leur salle de bains, une cuisine équipée, de vastes espaces de réception, une piscine intérieure, un ascenseur, trois cheminées au gaz et un garage pour trois voitures.",
                Rue = "Avenue du Lac", Numero = "38",
                CodePostal = "4020", Localite = "Liège",
                Prix = 1699000m, SurfaceHab = 428m, SurfaceTerrain = 1335m,
                NbChambres = 4, NbSdb = 7, NbToilettes = 8, NbEtage = 3,
                AnneeConstr = 2010, ConsEnergie = 190m,
                NumPeb = "PEB-DEMO-LIEGE-2026-001",
                AGarage = true, AParking = true, AJardin = true, ATerrasse = true,
                ACave = true, AAscenseur = true, APiscine = true, ACheminee = true,
                StatutPublication = StatutAnnonce.Publiee, EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Appartement"],
                TypeTransaction = typesTransactions["Vente"],
                PebBien = pebs["C"],
                Etat = etats["Bon état"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Namur"],
                TypeChauffage = chauffages["Gaz"],

                Titre = "Duplex 3 chambres à Namur (démo)",
                Description = "Duplex rénové à proximité du centre, terrasse ensoleillée.",
                Rue = "Rue de Bruxelles", Numero = "56", Boite = "2",
                CodePostal = "5000", Localite = "Namur", Prix = 325000m,
                SurfaceHab = 132m, SurfaceTerrasse = 20m, Etage = 2, NbChambres = 3,
                NbSdb = 2, NbToilettes = 2, ATerrasse = true, ACave = true,
                StatutPublication = StatutAnnonce.Publiee, EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Maison"],
                TypeTransaction = typesTransactions["Vente"],
                PebBien = pebs["E"],
                Etat = etats["À rafraîchir"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Liège"],
                TypeConfiguration = configurations["2 façades"],
                TypeChauffage = chauffages["Gaz"],

                Titre = "Maison mitoyenne à Seraing (démo)",
                Description = "Maison à rafraîchir avec cour et deux chambres.",
                Rue = "Rue du Pairay", Numero = "72", CodePostal = "4100", Localite = "Seraing",
                Prix = 169000m, SurfaceHab = 105m, SurfaceTerrain = 140m,
                NbChambres = 2, NbSdb = 1, NbToilettes = 1, ACave = true,
                StatutPublication = StatutAnnonce.Publiee, EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Appartement"],
                TypeTransaction = typesTransactions["Location"],
                PebBien = pebs["C"],
                Etat = etats["Bon état"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Hainaut"],
                TypeChauffage = chauffages["Gaz"],

                Titre = "Appartement 1 chambre à louer à Mons (démo)",
                Description = "Appartement fonctionnel à louer, loyer mensuel hors charges.",
                Rue = "Rue de la Coupe", Numero = "28", Boite = "4",
                CodePostal = "7000", Localite = "Mons", Prix = 720m,
                SurfaceHab = 58m, Etage = 2, NbChambres = 1, NbSdb = 1,
                NbToilettes = 1, StatutPublication = StatutAnnonce.Publiee,
                EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Terrain"],
                TypeTransaction = typesTransactions["Vente"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Liège"],

                Titre = "Terrain à bâtir à Waremme (démo)",
                Description = "Terrain constructible à proximité des commodités ; surface de terrain uniquement.",
                Rue = "Rue de Huy", Numero = "19", CodePostal = "4300", Localite = "Waremme",
                Prix = 99000m, SurfaceTerrain = 820m,
                StatutPublication = StatutAnnonce.Publiee, EstAdresseConfidentielle = true
            },
            new BienEntity
            {
                TypeBien = typesBien["Maison"],
                TypeTransaction = typesTransactions["Vente"],
                PebBien = pebs["C"],
                Etat = etats["Bon état"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Brabant wallon"],
                TypeConfiguration = configurations["3 façades"],
                TypeChauffage = chauffages["Gaz"],

                Titre = "Maison 4 chambres à Waterloo (démo)",
                Description = "Maison familiale quatre chambres avec jardin et garage.",
                Rue = "Chaussée de Bruxelles", Numero = "176",
                CodePostal = "1410", Localite = "Waterloo", Prix = 465000m,
                SurfaceHab = 185m, SurfaceTerrain = 470m, SurfaceJard = 280m,
                NbChambres = 4, NbSdb = 2, NbToilettes = 2, AGarage = true,
                AJardin = true, ATerrasse = true, StatutPublication = StatutAnnonce.Publiee,
                EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Commerce / Bureau"],
                TypeTransaction = typesTransactions["Location"],
                PebBien = pebs["D"],
                Etat = etats["Bon état"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Hainaut"],
                TypeChauffage = chauffages["Gaz"],

                Titre = "Commerce à louer à Charleroi (démo)",
                Description = "Surface commerciale en rez-de-chaussée. Loyer mensuel hors charges.",
                Rue = "Rue de la Montagne", Numero = "39",
                CodePostal = "6000", Localite = "Charleroi", Prix = 1150m,
                SurfaceHab = 96m, NbToilettes = 1,
                StatutPublication = StatutAnnonce.Publiee, EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Maison"],
                TypeTransaction = typesTransactions["Vente"],
                PebBien = pebs["D"],
                Etat = etats["Bon état"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Liège"],
                TypeConfiguration = configurations["3 façades"],
                TypeChauffage = chauffages["Mazout"],

                Titre = "Maison de campagne à Huy (démo)",
                Description = "Maison avec grand jardin, cave et dépendances.",
                Rue = "Rue du Marché", Numero = "17", CodePostal = "4500", Localite = "Huy",
                Prix = 249000m, SurfaceHab = 155m, SurfaceTerrain = 640m,
                SurfaceJard = 420m, NbChambres = 3, NbSdb = 1, NbToilettes = 2,
                AJardin = true, ACave = true, AGrenier = true, AParking = true,
                StatutPublication = StatutAnnonce.Publiee, EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Maison"],
                TypeTransaction = typesTransactions["Vente"],
                PebBien = pebs["F"],
                Etat = etats["À rénover"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Namur"],
                TypeConfiguration = configurations["4 façades"],
                TypeChauffage = chauffages["Mazout"],

                Titre = "Maison 4 façades avec jardin à Brûly (démo)",
                Description = "Maison quatre façades située rue Try Pochaux à Brûly (Couvin), dans un environnement isolé et verdoyant. Elle offre environ 93 m² habitables sur un terrain de 915 m², avec un jardin de 818 m² et une terrasse. Le séjour mesure 34 m² et la cuisine semi-équipée 8 m². L'étage comprend deux chambres de 24 m² et 7 m², une salle de bains avec douche, un WC séparé et un grenier de 5 m². Le bâtiment, construit en 1969, est à rénover. Chauffage central au mazout avec thermostat d'ambiance et radiateurs à vannes thermostatiques, insert à bois, châssis PVC double vitrage, câble TV et accès adapté aux personnes à mobilité réduite. PEB F (459 kWh/m².an), émission de CO₂ de 114 kg/m², consommation théorique totale de 51 580 kWh/an. Installation électrique non conforme. Bien situé hors zone inondable, disponible à partir du 2 janvier 2027. Revenu cadastral : 337 €.",
                Rue = "Rue Try Pochaux", Numero = "17",
                CodePostal = "5660", Localite = "Brûly",
                Prix = 127000m, SurfaceHab = 93m, SurfaceTerrain = 915m,
                SurfaceJard = 818m, SurfaceTerrasse = 1m, NbChambres = 2,
                NbSdb = 1, NbToilettes = 1, NbEtage = 1, AnneeConstr = 1969,
                ConsEnergie = 459m, NumPeb = "20261020028601",
                AJardin = true, ATerrasse = true, AGrenier = true,
                AAscenseur = false, APiscine = false, ACheminee = true,
                StatutPublication = StatutAnnonce.Publiee,
                EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Appartement"],
                TypeTransaction = typesTransactions["Vente"],
                PebBien = pebs["D"],
                Etat = etats["À rénover"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Disponible],
                Province = provinces["Liège"],
                TypeChauffage = chauffages["Gaz"],

                Titre = "Appartement en brouillon à Verviers (démo)",
                Description = "Annonce non publiée pour tester la visibilité et les brouillons.",
                Rue = "Rue du Collège", Numero = "8", Boite = "1",
                CodePostal = "4800", Localite = "Verviers", Prix = 139000m,
                SurfaceHab = 66m, NbChambres = 2, NbSdb = 1, NbToilettes = 1,
                StatutPublication = StatutAnnonce.Brouillon, EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Maison"],
                TypeTransaction = typesTransactions["Vente"],
                PebBien = pebs["B"],
                Etat = etats["Bon état"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Vendu],
                EtatCommercialModifieLeUtc = new DateTime(2026, 11, 28, 15, 0, 0, DateTimeKind.Utc),
                Province = provinces["Liège"],
                TypeConfiguration = configurations["3 façades"],
                TypeChauffage = chauffages["Gaz"],
                Annonceur = agentDemo,

                Titre = "Maison de maître rénovée à Cointe (démo)",
                Description = "Bien vendu de démonstration pour la vitrine de l'agence Immo Meuse.",
                Rue = "Boulevard Gustave Kleyer", Numero = "51",
                CodePostal = "4000", Localite = "Liège", Prix = 395000m,
                SurfaceHab = 185m, NbChambres = 4, NbSdb = 2, NbToilettes = 2,
                StatutPublication = StatutAnnonce.Publiee, EstAdresseConfidentielle = false
            },
            new BienEntity
            {
                TypeBien = typesBien["Appartement"],
                TypeTransaction = typesTransactions["Vente"],
                PebBien = pebs["A"],
                Etat = etats["Neuf"],
                EtatVente = etatsVente[EtatsCommerciauxBien.Vendu],
                EtatCommercialModifieLeUtc = new DateTime(2026, 12, 4, 11, 30, 0, DateTimeKind.Utc),
                Province = provinces["Liège"],
                TypeChauffage = chauffages["Pompe à chaleur"],
                Annonceur = agentDemo,

                Titre = "Penthouse avec vue sur la Meuse à Liège (démo)",
                Description = "Bien vendu récemment de démonstration pour la page publique de l'agence.",
                Rue = "Quai de Rome", Numero = "14", Boite = "8",
                CodePostal = "4000", Localite = "Liège", Prix = 445000m,
                SurfaceHab = 128m, NbChambres = 3, NbSdb = 2, NbToilettes = 2,
                StatutPublication = StatutAnnonce.Publiee, EstAdresseConfidentielle = false
            }
        };

        var datePublicationInitiale =
            new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

        for (int index = 0; index < biensDemo.Count; index++)
        {
            biensDemo[index].Annonceur ??= index % 2 == 0
                ? proprietaireDemo
                : agentDemo;

            if (biensDemo[index].StatutPublication == StatutAnnonce.Publiee)
            {
                biensDemo[index].DatePublication =
                    datePublicationInitiale.AddDays(index);
            }
        }

        foreach (var bien in biensDemo)
        {
            var existant = await db.Biens.FirstOrDefaultAsync(x => x.Titre == bien.Titre);
            if (existant is null)
            {
                db.Biens.Add(bien);
            }
            else
            {
                // Complète aussi les anciennes données démo qui auraient
                // été enregistrées avant l'ajout des relations EF Core.
                existant.TypeBien ??= bien.TypeBien;
                existant.TypeTransaction ??= bien.TypeTransaction;
                existant.PebBien ??= bien.PebBien;
                existant.Etat ??= bien.Etat;
                if (existant.EtatVenteId is null)
                {
                    existant.EtatVente = bien.EtatVente;
                }
                existant.Province ??= bien.Province;
                existant.TypeConfiguration ??= bien.TypeConfiguration;
                existant.TypeChauffage ??= bien.TypeChauffage;
                existant.DatePublication ??= bien.DatePublication;

                existant.Etage = bien.Etage;
                existant.NbEtage = bien.NbEtage;
            }
        }
        await db.SaveChangesAsync();

        // 4) Relations N-N ne dépendant pas d'un compte utilisateur.
        var agenceLiege = await db.Agences.SingleAsync(x => x.Nom == "Immo Meuse (démo)");
        var agenceNamur = await db.Agences.SingleAsync(x => x.Nom == "Habitat Mosan (démo)");
        var specTransport = await db.Specifications.SingleAsync(x => x.Titre == "Proximité des transports");
        var specIsolation = await db.Specifications.SingleAsync(x => x.Titre == "Isolation renforcée");
        var specExterieur = await db.Specifications.SingleAsync(x => x.Titre == "Espace extérieur");
        await AddAgenceSpecIfMissing(db, agenceLiege.Id, specTransport.Id);
        await AddAgenceSpecIfMissing(db, agenceLiege.Id, specIsolation.Id);
        await AddAgenceSpecIfMissing(db, agenceNamur.Id, specExterieur.Id);

        var maisonLiege = await db.Biens.SingleAsync(x => x.Titre == "Maison 3 chambres avec jardin à Liège (démo)");
        var studioLiege = await db.Biens.SingleAsync(x => x.Titre == "Studio à louer près de l'université (démo)");

        // Images publiques de démonstration. Les fichiers correspondants sont
        // servis par ImmoSphere.Api depuis wwwroot/images/properties/demo.
        var imagesDemo = new Dictionary<string, (string Chemin, int Ordre, string TexteAlternatif)[]>
        {
            ["Maison 3 chambres avec jardin à Liège (démo)"] =
            [
                ("/images/properties/demo/maison.png", 0, "Façade de la maison avec jardin à Liège")
            ],
            ["Appartement 2 chambres à Liège-Centre (démo)"] =
            [
                ("/images/properties/demo/appartement-lumineux.jpg", 0, "Pièce de vie lumineuse de l'appartement à Liège"),
                ("/images/properties/demo/appartement.png", 1, "Façade d'un appartement à Liège"),
                ("/images/properties/demo/penthouse.png", 2, "Vue complémentaire de l'appartement à Liège")
            ],
            ["Studio à louer près de l'université (démo)"] =
            [
                ("/images/properties/demo/appartement.png", 0, "Vue du studio à louer près de l'université")
            ],
            ["Villa 4 façades à Spa (démo)"] =
            [
                ("/images/properties/demo/villa.png", 0, "Façade de la villa quatre façades à Spa")
            ],
            ["Maison de standing avec piscine à Geraardsbergen (démo)"] =
            [
                ("/images/properties/demo/maison-geraardsbergen-piscine.jpg", 0, "Façade arrière, terrasse et piscine de la maison à Geraardsbergen"),
                ("/images/properties/demo/maison-geraardsbergen-cuisine.jpg", 1, "Cuisine ouverte et équipée de la maison à Geraardsbergen"),
                ("/images/properties/demo/maison-geraardsbergen-salle-a-manger.jpg", 2, "Salle à manger lumineuse ouverte sur le séjour"),
                ("/images/properties/demo/maison-geraardsbergen-salon-cheminee.jpg", 3, "Salon avec cheminée de la maison à Geraardsbergen"),
                ("/images/properties/demo/maison-geraardsbergen-hall-escalier.jpg", 4, "Hall d'entrée et escalier de la maison"),
                ("/images/properties/demo/maison-geraardsbergen-couloir.jpg", 5, "Couloir desservant les pièces de la maison")
            ],
            ["Villa de prestige au bord de l’eau à Liège (démo)"] =
            [
                ("/images/properties/demo/maison-liege-lac-facade.jpg", 0, "Vue aérienne de la villa et de son environnement au bord de l’eau"),
                ("/images/properties/demo/maison-liege-lac-facade-nuit.jpg", 1, "Façade avant éclairée de la villa à la tombée de la nuit"),
                ("/images/properties/demo/maison-liege-lac-cuisine.jpg", 2, "Cuisine équipée ouverte sur les espaces de vie"),
                ("/images/properties/demo/maison-liege-lac-sejour.jpg", 3, "Séjour avec cheminée de la villa"),
                ("/images/properties/demo/maison-liege-lac-salle-a-manger.jpg", 4, "Salle à manger et hall d’entrée de la villa")
            ],
            ["Duplex 3 chambres à Namur (démo)"] =
            [
                ("/images/properties/demo/duplex.png", 0, "Vue extérieure du duplex à Namur")
            ],
            ["Maison mitoyenne à Seraing (démo)"] =
            [
                ("/images/properties/demo/maison.png", 0, "Façade de la maison mitoyenne à Seraing")
            ],
            ["Appartement 1 chambre à louer à Mons (démo)"] =
            [
                ("/images/properties/demo/appartement.png", 0, "Vue de l'appartement à louer à Mons")
            ],
            ["Maison 4 chambres à Waterloo (démo)"] =
            [
                ("/images/properties/demo/maison.png", 0, "Façade de la maison familiale à Waterloo")
            ],
            ["Commerce à louer à Charleroi (démo)"] =
            [
                ("/images/properties/demo/appartement-lumineux.jpg", 0, "Intérieur du commerce à louer à Charleroi")
            ],
            ["Maison de campagne à Huy (démo)"] =
            [
                ("/images/properties/demo/maison.png", 0, "Façade de la maison de campagne à Huy")
            ],
            ["Maison 4 façades avec jardin à Brûly (démo)"] =
            [
                ("/images/properties/demo/maison-bruly-01.jpg", 0, "Vue extérieure de la maison quatre façades à Brûly"),
                ("/images/properties/demo/maison-bruly-02.jpg", 1, "Façade de la maison à Brûly"),
                ("/images/properties/demo/maison-bruly-03.jpg", 2, "Vue complémentaire de la propriété à Brûly 1"),
                ("/images/properties/demo/maison-bruly-04.jpg", 3, "Vue complémentaire de la propriété à Brûly 2"),
                ("/images/properties/demo/maison-bruly-05.jpg", 4, "Vue complémentaire de la propriété à Brûly 3"),
                ("/images/properties/demo/maison-bruly-06.jpg", 5, "Vue complémentaire de la propriété à Brûly 4"),
                ("/images/properties/demo/maison-bruly-07.jpg", 6, "Vue complémentaire de la propriété à Brûly 5"),
                ("/images/properties/demo/maison-bruly-08.jpg", 7, "Vue complémentaire de la propriété à Brûly 6"),
                ("/images/properties/demo/maison-bruly-09.jpg", 8, "Vue complémentaire de la propriété à Brûly 7"),
                ("/images/properties/demo/maison-bruly-10.jpg", 9, "Vue complémentaire de la propriété à Brûly 8"),
                ("/images/properties/demo/maison-bruly-11.jpg", 10, "Vue complémentaire de la propriété à Brûly 9"),
                ("/images/properties/demo/maison-bruly-12.jpg", 11, "Vue complémentaire de la propriété à Brûly 10"),
                ("/images/properties/demo/maison-bruly-13.jpg", 12, "Vue complémentaire de la propriété à Brûly 11"),
                ("/images/properties/demo/maison-bruly-14.jpg", 13, "Vue complémentaire de la propriété à Brûly 12"),
                ("/images/properties/demo/maison-bruly-15.jpg", 14, "Vue complémentaire de la propriété à Brûly 13"),
                ("/images/properties/demo/maison-bruly-16.jpg", 15, "Vue complémentaire de la propriété à Brûly 14"),
                ("/images/properties/demo/maison-bruly-17.jpg", 16, "Vue complémentaire de la propriété à Brûly 15"),
                ("/images/properties/demo/maison-bruly-18.jpg", 17, "Vue complémentaire de la propriété à Brûly 16"),
                ("/images/properties/demo/maison-bruly-19.jpg", 18, "Vue complémentaire de la propriété à Brûly 17"),
                ("/images/properties/demo/maison-bruly-20.jpg", 19, "Vue complémentaire de la propriété à Brûly 18"),
                ("/images/properties/demo/maison-bruly-21.jpg", 20, "Vue complémentaire de la propriété à Brûly 19"),
                ("/images/properties/demo/maison-bruly-22.jpg", 21, "Vue complémentaire de la propriété à Brûly 20"),
                ("/images/properties/demo/maison-bruly-23.jpg", 22, "Vue complémentaire de la propriété à Brûly 21"),
                ("/images/properties/demo/maison-bruly-24.jpg", 23, "Vue complémentaire de la propriété à Brûly 22"),
                ("/images/properties/demo/maison-bruly-25.jpg", 24, "Vue complémentaire de la propriété à Brûly 23"),
                ("/images/properties/demo/maison-bruly-26.jpg", 25, "Vue complémentaire de la propriété à Brûly 24"),
                ("/images/properties/demo/maison-bruly-27.jpg", 26, "Vue complémentaire de la propriété à Brûly 25"),
                ("/images/properties/demo/maison-bruly-28.jpg", 27, "Vue complémentaire de la propriété à Brûly 26")
            ],
            ["Appartement en brouillon à Verviers (démo)"] =
            [
                ("/images/properties/demo/penthouse.png", 0, "Vue de l'appartement en brouillon à Verviers")
            ],
            ["Maison de maître rénovée à Cointe (démo)"] =
            [
                ("/images/properties/demo/maison.png", 0, "Façade de la maison de maître vendue à Cointe")
            ],
            ["Penthouse avec vue sur la Meuse à Liège (démo)"] =
            [
                ("/images/properties/demo/penthouse.png", 0, "Terrasse du penthouse vendu à Liège")
            ]
        };

        foreach (var association in imagesDemo)
        {
            var bien = await db.Biens.SingleAsync(
                x => x.Titre == association.Key);
            await AddImagesIfMissingAsync(
                db,
                bien,
                association.Value);
        }

        var maison360 = await db.Biens.SingleAsync(
            x => x.Titre == "Maison de standing avec piscine à Geraardsbergen (démo)");
        await AddVues360IfMissingAsync(
            db,
            maison360,
            [
                ("Chambre principale", "/images/properties/demo/360/maison-geraardsbergen-chambre-principale.jpg", 0, "Vue panoramique à 360 degrés de la chambre principale"),
                ("Chambre avec dressing", "/images/properties/demo/360/maison-geraardsbergen-chambre-dressing.jpg", 1, "Vue panoramique à 360 degrés d'une chambre avec dressing"),
                ("Cuisine équipée", "/images/properties/demo/360/maison-geraardsbergen-cuisine.jpg", 2, "Vue panoramique à 360 degrés de la cuisine équipée"),
                ("Salle de bains", "/images/properties/demo/360/maison-geraardsbergen-salle-de-bains.jpg", 3, "Vue panoramique à 360 degrés de la salle de bains"),
                ("Chambre d'invités", "/images/properties/demo/360/maison-geraardsbergen-chambre-invites.jpg", 4, "Vue panoramique à 360 degrés de la chambre d'invités")
            ]);

        var villaLiege360 = await db.Biens.SingleAsync(
            x => x.Titre == "Villa de prestige au bord de l’eau à Liège (démo)");
        await AddVues360IfMissingAsync(
            db,
            villaLiege360,
            [
                ("Galerie", "/images/properties/demo/360/maison-liege-galerie.jpg", 0, "Vue panoramique à 360 degrés de la galerie"),
                ("Salle à manger", "/images/properties/demo/360/maison-liege-salle-a-manger.jpg", 1, "Vue panoramique à 360 degrés de la salle à manger"),
                ("Bureau", "/images/properties/demo/360/maison-liege-bureau.jpg", 2, "Vue panoramique à 360 degrés du bureau"),
                ("Cuisine", "/images/properties/demo/360/maison-liege-cuisine.jpg", 3, "Vue panoramique à 360 degrés de la cuisine"),
                ("Séjour", "/images/properties/demo/360/maison-liege-sejour.jpg", 4, "Vue panoramique à 360 degrés du séjour")
            ]);

        var infoNegociable = await db.InformationsAnnexes.SingleAsync(x => x.Libelle == "Prix négociable");
        var infoFrais = await db.InformationsAnnexes.SingleAsync(x => x.Libelle == "Frais à charge de l'acquéreur");
        var infoRevenuCadastral = await db.InformationsAnnexes.SingleAsync(x => x.Libelle == "Revenu cadastral disponible");
        var infoCharges = await db.InformationsAnnexes.SingleAsync(x => x.Libelle == "Charges mensuelles");
        var maisonGeraardsbergen = await db.Biens.SingleAsync(
            x => x.Titre == "Maison de standing avec piscine à Geraardsbergen (démo)");
        var maisonBruly = await db.Biens.SingleAsync(
            x => x.Titre == "Maison 4 façades avec jardin à Brûly (démo)");
        await AddBienInfoIfMissing(db, maisonLiege.Id, infoNegociable.Id);
        await AddBienInfoIfMissing(db, maisonGeraardsbergen.Id, infoFrais.Id);
        await AddBienInfoIfMissing(db, maisonGeraardsbergen.Id, infoRevenuCadastral.Id);
        await AddBienInfoIfMissing(db, maisonBruly.Id, infoRevenuCadastral.Id);
        await AddBienInfoIfMissing(db, studioLiege.Id, infoCharges.Id);

        // 5) Quelques créneaux de visite. Insérés uniquement si aucun
        // créneau n'existe, pour ne pas créer de doublons à chaque démarrage.
        if (!await db.Disponibilites.AnyAsync())
        {
            var libre = await db.StatutsDisponibilite
                .SingleAsync(
                    x => x.Libelle == StatutsDisponibilite.Libre);

            var fuseauHoraire = TimeZoneInfo
                .FindSystemTimeZoneById("Europe/Brussels");

            var maintenant = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow,
                fuseauHoraire);

            var date = DateOnly
                .FromDateTime(maintenant)
                .AddDays(7);

            await db.Entry(maisonLiege).Reference(b => b.EtatVente).LoadAsync();
            await db.Entry(studioLiege).Reference(b => b.EtatVente).LoadAsync();

            var disponibilitesDemo = new[]
            {
                new DisponibiliteEntity
                {
                    Bien = maisonLiege,
                    StatutDisponibilite = libre,
                    Date = date,
                    Heure = new TimeOnly(10, 0),
                    DureeMinutes = 30
                },
                new DisponibiliteEntity
                {
                    Bien = maisonLiege,
                    StatutDisponibilite = libre,
                    Date = date,
                    Heure = new TimeOnly(14, 0),
                    DureeMinutes = 60
                },
                new DisponibiliteEntity
                {
                    Bien = maisonLiege,
                    StatutDisponibilite = libre,
                    Date = date.AddDays(1),
                    Heure = new TimeOnly(11, 30),
                    DureeMinutes = 45
                },
                new DisponibiliteEntity
                {
                    Bien = studioLiege,
                    StatutDisponibilite = libre,
                    Date = date.AddDays(1),
                    Heure = new TimeOnly(15, 0),
                    DureeMinutes = 15
                }
            };

            db.Disponibilites.AddRange(disponibilitesDemo.Where(d =>
                d.Bien is { StatutPublication: StatutAnnonce.Publiee } bien
                && EtatsCommerciauxBien.AutoriseVisites(bien.EtatVente?.Libelle)));
        }

        // Les tables dépendant d'un compte utilisateur (favoris, avis,
        // souscriptions, RDV, agences administrées) ne sont PAS remplies ici.
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static async Task SeedLookupAsync<TEntity>(
        DbSet<TEntity> set,
        Func<TEntity, string> getLabel,
        Func<string, TEntity> create,
        params string[] labels) where TEntity : class
    {
        var dejaPresents = (await set.ToListAsync())
            .Select(getLabel)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var label in labels)
            if (dejaPresents.Add(label)) set.Add(create(label));
    }

    private static async Task AddAgenceSpecIfMissing(ApplicationDbContext db, int agenceId, int specId)
    {
        if (!await db.AgencesSpecifications.AnyAsync(x => x.AgenceId == agenceId && x.SpecificationId == specId))
            db.AgencesSpecifications.Add(new AgenceSpecificationEntity { AgenceId = agenceId, SpecificationId = specId });
    }

    private static async Task AddBienInfoIfMissing(ApplicationDbContext db, int bienId, int infoId)
    {
        if (!await db.BiensInformationsAnnexes.AnyAsync(x => x.BienId == bienId && x.InformationAnnexeId == infoId))
            db.BiensInformationsAnnexes.Add(new BienInformationAnnexeEntity { BienId = bienId, InformationAnnexeId = infoId });
    }

    private static async Task AddImagesIfMissingAsync(
        ApplicationDbContext db,
        BienEntity bien,
        IEnumerable<(string Chemin, int Ordre, string TexteAlternatif)> images)
    {
        var cheminsExistants = (await db.Images
            .Where(image => image.BienId == bien.Id)
            .Select(image => image.Chemin)
            .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var image in images)
        {
            if (!cheminsExistants.Add(image.Chemin))
                continue;

            db.Images.Add(new ImageEntity
            {
                Bien = bien,
                Chemin = image.Chemin,
                Ordre = image.Ordre,
                TexteAlternatif = image.TexteAlternatif
            });
        }
    }

    private static async Task AddVues360IfMissingAsync(
        ApplicationDbContext db,
        BienEntity bien,
        IEnumerable<(string Libelle, string Chemin, int Ordre, string TexteAlternatif)> vues)
    {
        var vuesExistantes = await db.Vues360
            .Where(vue => vue.BienId == bien.Id)
            .Select(vue => new { vue.Chemin, vue.Ordre })
            .ToListAsync();

        var cheminsExistants = vuesExistantes
            .Select(vue => vue.Chemin)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var ordresExistants = vuesExistantes
            .Select(vue => vue.Ordre)
            .ToHashSet();

        foreach (var vue in vues)
        {
            if (!cheminsExistants.Add(vue.Chemin) || !ordresExistants.Add(vue.Ordre))
                continue;

            db.Vues360.Add(new Vue360Entity
            {
                Bien = bien,
                Libelle = vue.Libelle,
                Chemin = vue.Chemin,
                Ordre = vue.Ordre,
                TexteAlternatif = vue.TexteAlternatif
            });
        }
    }
}
