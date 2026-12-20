using System.Net;
using System.Text;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Infrastructure.Connectivity;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class BienRepositoryTest
{
    [TestMethod]
    [DataRow(false, 4)]
    [DataRow(true, 3)]
    public async Task RattrapageCouvertureInternetEstRelancableEtAlimenteLaFicheEtLaRecherche(
        bool avecCoordonnees, int nombreAppelsAttendu)
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        var introuvable = DraftEntity(10, 7, StatutAnnonce.Publiee);
        var publie = DraftEntity(11, 7, StatutAnnonce.Publiee);
        publie.Rue = "Rue des Prés";
        publie.Numero = "10";
        publie.CodePostal = "5380";
        if (avecCoordonnees)
        {
            publie.IdentifiantAdresseBest = "best/adresse/11";
            publie.AdresseLatitude = 50.53674;
            publie.AdresseLongitude = 4.96914;
        }
        var brouillon = DraftEntity(12, 7, StatutAnnonce.Brouillon);
        context.Biens.AddRange(introuvable, publie, brouillon);
        await context.SaveChangesAsync();

        using var handler = new RattrapageHttpHandler();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://couverture.example/") };
        var verification = new VerificationCouvertureInternet(new BestAddressGeocoder(http), new IbptFixedInternetClient(http));
        var rattrapage = new RattrapageCouvertureInternet(new BienCouvertureInternetRepository(context), verification);
        using var sortie = new StringWriter();
        CancellationToken token = CancellationToken.None;

        Assert.AreEqual(0, await rattrapage.ExecuterAsync(false, 2, 0, sortie, token));
        StringAssert.Contains(sortie.ToString(), "10, 11");
        Assert.AreEqual(0, handler.NombreAppels);
        Assert.AreEqual(0, await context.CouverturesInternetBiens.CountAsync(token));

        Assert.AreEqual(1, await rattrapage.ExecuterAsync(true, 1, 0, sortie, token));
        StringAssert.Contains(sortie.ToString(), "Bien 10 : adresse introuvable");
        Assert.AreEqual(0, await rattrapage.ExecuterAsync(true, 2, 10, sortie, token));
        Assert.AreEqual(nombreAppelsAttendu, handler.NombreAppels);
        Assert.AreEqual(3, await context.CouverturesInternetBiens.CountAsync(token));
        Assert.AreEqual(2, await context.CouverturesInternetBiens.CountAsync(c => c.Statut == "aucun_resultat", token));
        Assert.AreEqual(0, await rattrapage.ExecuterAsync(true, 2, 10, sortie, token));
        Assert.AreEqual(nombreAppelsAttendu, handler.NombreAppels);

        var repository = CreateRepository(context);
        Bien fiche = await repository.GetPublishedBienByIdAsync(11, token);
        Assert.AreEqual(30m, fiche.CouvertureInternet.Single().DescendantMinMbps);
        var recherche = await repository.SearchAsync(new CriteresRechercheBiens { DebitInternetMinMbps = 30m }, token);
        Assert.AreEqual(11, recherche.Biens.Single().Id);
    }

    private sealed class RattrapageHttpHandler : HttpMessageHandler
    {
        public int NombreAppels { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            NombreAppels++;
            string body = request.RequestUri!.AbsolutePath.EndsWith("/addresses", StringComparison.Ordinal)
                ? """
                    {"items":[{"status":"current","houseNumber":"10","hasPostalInfo":{"postCode":"5380"},
                    "addressPosition":{"wgs84":{"lat":50.53674,"long":4.96914}}}]}
                    """
                : request.RequestUri.Query.Contains("Proximus", StringComparison.Ordinal)
                    ? """
                        {"type":"FeatureCollection","features":[{
                        "geometry":{"type":"Point","coordinates":[4.96914,50.53674]},
                        "properties":{"Network":"FTTH/B","Technology":"XGSPON","Download":"30 - 100 Mbps"}}]}
                        """
                    : """{"type":"FeatureCollection","features":[]}""";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }

    [TestMethod]
    public async Task CreateDraftShouldPersistServerControlledValues()
    {
        await using var context = CreateContext();
        context.Utilisateurs.Add(new UtilisateurEntity
        {
            Id = 7,
            IdentityUserId = "identity-user-42",
            Nom = "Dupont",
            Prenom = "Léa"
        });
        context.TypesBien.Add(new TypeBienEntity
        {
            Id = 3,
            Libelle = "Maison"
        });
        context.TypesTransaction.Add(new TypeTransactionEntity
        {
            Id = 5,
            Libelle = "Vente"
        });
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        ResultatCreationBrouillonBien result =
            await repository.CreateDraftAsync(
                "identity-user-42",
                3,
                5,
                CancellationToken.None);

        Assert.AreEqual(StatutCreationBrouillonBien.Cree, result.Statut);
        Assert.IsNotNull(result.BienId);
        BienEntity entity = await context.Biens.SingleAsync();
        Assert.AreEqual(7, entity.AnnonceurId);
        Assert.AreEqual(3, entity.TypeBienId);
        Assert.AreEqual(5, entity.TypeTransactionId);
        Assert.AreEqual(StatutAnnonce.Brouillon, entity.StatutPublication);
        Assert.IsNull(entity.DatePublication);
    }

    [TestMethod]
    public async Task CreateDraftShouldRejectUnknownUserProfile()
    {
        await using var context = CreateContext();
        var repository = CreateRepository(context);

        ResultatCreationBrouillonBien result =
            await repository.CreateDraftAsync(
                "unknown-identity",
                1,
                1,
                CancellationToken.None);

        Assert.AreEqual(
            StatutCreationBrouillonBien.UtilisateurIntrouvable,
            result.Statut);
        Assert.AreEqual(0, await context.Biens.CountAsync());
    }

    [TestMethod]
    public async Task CreateDraftShouldRejectUnknownPropertyType()
    {
        await using var context = CreateContext();
        context.Utilisateurs.Add(new UtilisateurEntity
        {
            Id = 7,
            IdentityUserId = "identity-user-42"
        });
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        ResultatCreationBrouillonBien result =
            await repository.CreateDraftAsync(
                "identity-user-42",
                404,
                1,
                CancellationToken.None);

        Assert.AreEqual(
            StatutCreationBrouillonBien.TypeBienIntrouvable,
            result.Statut);
        Assert.AreEqual(0, await context.Biens.CountAsync());
    }

    [TestMethod]
    public async Task CreateDraftShouldRejectUnknownTransactionType()
    {
        await using var context = CreateContext();
        context.Utilisateurs.Add(new UtilisateurEntity
        {
            Id = 7,
            IdentityUserId = "identity-user-42"
        });
        context.TypesBien.Add(new TypeBienEntity
        {
            Id = 3,
            Libelle = "Maison"
        });
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        ResultatCreationBrouillonBien result =
            await repository.CreateDraftAsync(
                "identity-user-42",
                3,
                404,
                CancellationToken.None);

        Assert.AreEqual(
            StatutCreationBrouillonBien.TypeTransactionIntrouvable,
            result.Statut);
        Assert.AreEqual(0, await context.Biens.CountAsync());
    }

    [TestMethod]
    public async Task GetMyDraftsShouldFilterByOwnerAndStatus()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.Biens.AddRange(
            DraftEntity(11, 7, StatutAnnonce.Brouillon),
            DraftEntity(12, 7, StatutAnnonce.Publiee),
            DraftEntity(13, 8, StatutAnnonce.Brouillon));
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        IReadOnlyList<BrouillonBienResume> drafts =
            await repository.GetMyDraftsAsync(
                "identity-owner",
                CancellationToken.None);

        Assert.AreEqual(1, drafts.Count);
        Assert.AreEqual(11, drafts[0].Id);
    }

    [TestMethod]
    public async Task GetDraftShouldHideAnotherUsersDraft()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.Biens.Add(DraftEntity(13, 8, StatutAnnonce.Brouillon));
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        BrouillonBienDetail? draft = await repository.GetDraftAsync(
            "identity-owner",
            13,
            CancellationToken.None);

        Assert.IsNull(draft);
    }

    [TestMethod]
    [DataRow(StatutAnnonce.Brouillon, "geodata.wallonie.be/id/Address/123/1")]
    [DataRow(StatutAnnonce.Publiee, null)]
    public async Task GetDraftShouldReturnOwnedListingAndBestAddressForEditing(StatutAnnonce statut, string? identifiantBest)
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        var entity = DraftEntity(12, 7, statut);
        entity.IdentifiantAdresseBest = identifiantBest;
        context.Biens.Add(entity);
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        BrouillonBienDetail? listing = await repository.GetDraftAsync(
            "identity-owner",
            12,
            CancellationToken.None);

        Assert.IsNotNull(listing);
        Assert.AreEqual(statut, listing.StatutPublication);
        Assert.AreEqual(identifiantBest, listing.IdentifiantAdresseBest);
    }

    [TestMethod]
    public async Task UpdateDraftShouldPreserveServerControlledValues()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.TypesBien.Add(new TypeBienEntity
        {
            Id = 2,
            Libelle = "Appartement"
        });
        context.TypesTransaction.Add(new TypeTransactionEntity
        {
            Id = 2,
            Libelle = "Location"
        });
        context.Biens.Add(DraftEntity(11, 7, StatutAnnonce.Brouillon));
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        StatutModificationBrouillonBien result =
            await repository.UpdateDraftAsync(
                "identity-owner",
                11,
                new ModificationBrouillonBien
                {
                    Titre = "Appartement rénové",
                    Prix = 950m,
                    SurfaceHabitable = 75m,
                    TypeBienId = 2,
                    TypeTransactionId = 2
                },
                CancellationToken.None);

        Assert.AreEqual(StatutModificationBrouillonBien.Modifie, result);
        BienEntity entity = await context.Biens.SingleAsync(b => b.Id == 11);
        Assert.AreEqual("Appartement rénové", entity.Titre);
        Assert.AreEqual(950m, entity.Prix);
        Assert.AreEqual(2, entity.TypeBienId);
        Assert.AreEqual(2, entity.TypeTransactionId);
        Assert.AreEqual(7, entity.AnnonceurId);
        Assert.AreEqual(StatutAnnonce.Brouillon, entity.StatutPublication);
        Assert.IsNull(entity.DatePublication);
    }

    [TestMethod]
    public async Task UpdateDraftShouldRejectUnknownReference()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.Biens.Add(DraftEntity(11, 7, StatutAnnonce.Brouillon));
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        StatutModificationBrouillonBien result =
            await repository.UpdateDraftAsync(
                "identity-owner",
                11,
                new ModificationBrouillonBien
                {
                    TypeBienId = 404,
                    TypeTransactionId = 1
                },
                CancellationToken.None);

        Assert.AreEqual(
            StatutModificationBrouillonBien.TypeBienIntrouvable,
            result);
    }

    [TestMethod]
    public async Task CouvertureInternetEnregistreTroisReseauxEtActualiseLesLignes()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.Biens.Add(DraftEntity(11, 7, StatutAnnonce.Brouillon));
        await context.SaveChangesAsync();
        var repository = new BienCouvertureInternetRepository(context);
        var brouillon = new BrouillonBienDetail { Id = 11 };
        var date = new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);
        FixedInternetCoverage proximus = new(
            "proximus", "Proximus", "FTTH/B", "XGSPON", "8500 - 10000 Mbps", "5000 - 8500 Mbps");

        Assert.IsTrue(await repository.EnregistrerAsync(
            "identity-owner", brouillon, [proximus], date, CancellationToken.None));

        var lignes = await context.CouverturesInternetBiens.ToDictionaryAsync(c => c.Operateur);
        Assert.HasCount(3, lignes);
        Assert.AreEqual("couverture_detectee", lignes["proximus"].Statut);
        Assert.AreEqual(8500m, lignes["proximus"].DescendantMinMbps);
        Assert.AreEqual(10000m, lignes["proximus"].DescendantMaxMbps);
        Assert.AreEqual(5000m, lignes["proximus"].MontantMinMbps);
        Assert.AreEqual(8500m, lignes["proximus"].MontantMaxMbps);
        Assert.AreEqual("aucun_resultat", lignes["voo"].Statut);
        Assert.AreEqual("aucun_resultat", lignes["wyre"].Statut);

        var secondeDate = date.AddMinutes(1);
        FixedInternetCoverage voo = new("voo", "VOO / Orange", "HFC", "DOCSIS", "1000+ Mbps", "25,5 Mbps");
        Assert.IsTrue(await repository.EnregistrerAsync(
            "identity-owner", brouillon, [voo], secondeDate, CancellationToken.None));
        Assert.IsFalse(await repository.EnregistrerAsync(
            "identity-owner", brouillon, [proximus], date, CancellationToken.None));

        lignes = await context.CouverturesInternetBiens.ToDictionaryAsync(c => c.Operateur);
        Assert.HasCount(3, lignes);
        Assert.AreEqual("aucun_resultat", lignes["proximus"].Statut);
        Assert.IsNull(lignes["proximus"].DescendantMinMbps);
        Assert.IsNull(lignes["proximus"].Technologie);
        Assert.AreEqual(1000m, lignes["voo"].DescendantMinMbps);
        Assert.IsNull(lignes["voo"].DescendantMaxMbps);
        Assert.AreEqual(25.5m, lignes["voo"].MontantMinMbps);
        Assert.AreEqual(25.5m, lignes["voo"].MontantMaxMbps);
        Assert.IsTrue(lignes.Values.All(c => c.VerifieLeUtc == secondeDate));
    }

    [TestMethod]
    [DataRow("10", 3)]
    [DataRow("12", 0)]
    public async Task CouvertureInternetResteValideUniquementPourLaMemeAdresse(
        string numeroApresModification, int nombreResultats)
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        BienEntity bien = DraftEntity(11, 7, StatutAnnonce.Brouillon);
        bien.Rue = "Rue du Trou du Sart";
        bien.Numero = "10";
        bien.CodePostal = "5380";
        bien.Localite = "Fernelmont";
        context.Biens.Add(bien);
        await context.SaveChangesAsync();
        var biens = CreateRepository(context);
        var couvertures = new BienCouvertureInternetRepository(context);
        BrouillonBienDetail? brouillon = await biens.GetDraftAsync("identity-owner", 11, CancellationToken.None);
        Assert.IsNotNull(brouillon);
        Assert.IsFalse(await couvertures.EnregistrerAsync(
            "identity-other", brouillon, [], DateTimeOffset.UtcNow, CancellationToken.None));
        Assert.IsTrue(await couvertures.EnregistrerAsync(
            "identity-owner", brouillon, [], DateTimeOffset.UtcNow, CancellationToken.None));

        var modification = new ModificationBrouillonBien
        {
            TypeBienId = 1,
            TypeTransactionId = 1,
            Titre = "Titre modifié",
            Rue = bien.Rue,
            Numero = numeroApresModification,
            CodePostal = bien.CodePostal,
            Localite = bien.Localite
        };
        Assert.AreEqual(StatutModificationBrouillonBien.Modifie, await biens.UpdateDraftAsync(
            "identity-owner", 11, modification, CancellationToken.None));
        Assert.AreEqual(nombreResultats, await context.CouverturesInternetBiens.CountAsync());

        if (nombreResultats == 0)
        {
            Assert.IsFalse(await couvertures.EnregistrerAsync(
                "identity-owner", brouillon, [], DateTimeOffset.UtcNow, CancellationToken.None));
        }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task UpdatePublishedListingShouldPreservePublicationStateAndDate(bool adresseModifiee)
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        DateTime publicationDate =
            new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        BienEntity listing = DraftEntity(12, 7, StatutAnnonce.Publiee);
        listing.DatePublication = publicationDate;
        context.Biens.Add(listing);
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        StatutModificationBrouillonBien result =
            await repository.UpdateDraftAsync(
                "identity-owner",
                12,
                new ModificationBrouillonBien
                {
                    Titre = "Maison publiée modifiée",
                    Rue = adresseModifiee ? "Nouvelle rue" : listing.Rue,
                    TypeBienId = 1,
                    TypeTransactionId = 1
                },
                CancellationToken.None);

        Assert.AreEqual(adresseModifiee
            ? StatutModificationBrouillonBien.AdressePublieeModifiee
            : StatutModificationBrouillonBien.Modifie, result);
        BienEntity updated = await context.Biens.SingleAsync(b => b.Id == 12);
        Assert.AreEqual("Maison publiée modifiée", updated.Titre);
        Assert.AreEqual(StatutAnnonce.Publiee, updated.StatutPublication);
        Assert.AreEqual(publicationDate, updated.DatePublication);
    }

    [TestMethod]
    public async Task DeleteDraftShouldOnlyDeleteOwnedDraft()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.Biens.AddRange(
            DraftEntity(11, 7, StatutAnnonce.Brouillon),
            DraftEntity(12, 7, StatutAnnonce.Publiee),
            DraftEntity(13, 8, StatutAnnonce.Brouillon));
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        bool publishedDeleted = await repository.DeleteDraftAsync(
            "identity-owner",
            12,
            CancellationToken.None);
        await Assert.ThrowsExactlyAsync<BienNonPossedeException>(() => repository.DeleteDraftAsync(
            "identity-owner",
            13,
            CancellationToken.None));
        bool ownDeleted = await repository.DeleteDraftAsync(
            "identity-owner",
            11,
            CancellationToken.None);

        Assert.IsFalse(publishedDeleted);
        Assert.IsTrue(ownDeleted);
        CollectionAssert.AreEquivalent(
            new[] { 12, 13 },
            await context.Biens.Select(b => b.Id).ToArrayAsync());
    }

    [TestMethod]
    public async Task DeleteListingShouldDeleteOwnedPublishedListingAndPreserveRecordedSales()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.Biens.AddRange(
            DraftEntity(11, 7, StatutAnnonce.Publiee),
            DraftEntity(12, 7, StatutAnnonce.Publiee),
            DraftEntity(13, 8, StatutAnnonce.Publiee));
        context.Ventes.Add(new VenteEntity
        {
            BienId = 12,
            AcheteurId = 8,
            VendeurId = 7,
            DateVente = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        await Assert.ThrowsExactlyAsync<BienNonPossedeException>(() =>
            repository.DeleteListingAsync("identity-owner", 13, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<BienAvecVenteException>(() =>
            repository.DeleteListingAsync("identity-owner", 12, CancellationToken.None));
        Assert.IsTrue(await repository.DeleteListingAsync("identity-owner", 11, CancellationToken.None));
        Assert.IsFalse(await repository.DeleteListingAsync("identity-owner", 11, CancellationToken.None));

        CollectionAssert.AreEquivalent(new[] { 12, 13 }, await context.Biens.Select(b => b.Id).ToArrayAsync());
        Assert.IsTrue(await context.Ventes.AnyAsync(vente => vente.BienId == 12));
    }

    [TestMethod]
    public async Task SimpleAgentShouldBeForbiddenFromActingOnColleagueListing()
    {
        await using var context = CreateContext();
        await SeedAgencyAgentsAsync(context);
        context.Biens.AddRange(
            DraftEntity(21, 102, StatutAnnonce.Brouillon),
            DraftEntity(22, 102, StatutAnnonce.Publiee));
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);
        var modification = new ModificationBrouillonBien { TypeBienId = 1, TypeTransactionId = 1, Titre = "Modifié" };

        Assert.AreEqual(
            StatutModificationBrouillonBien.Interdit,
            await repository.UpdateDraftAsync("identity-agent-1", 21, modification, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<BienNonPossedeException>(
            () => repository.DeleteDraftAsync("identity-agent-1", 21, CancellationToken.None));
        Assert.AreEqual(
            StatutPublicationAnnonce.Interdit,
            await repository.PublishAsync("identity-agent-1", 21, DateTime.UtcNow, CancellationToken.None));
        Assert.AreEqual(
            StatutRetraitAnnonce.Interdit,
            await repository.WithdrawAsync("identity-agent-1", 22, CancellationToken.None));
    }

    [TestMethod]
    public async Task AgencyManagerShouldManageColleagueListingsInSameAgencyOnly()
    {
        await using var context = CreateContext();
        await SeedAgencyAgentsAsync(context);
        context.Biens.AddRange(
            DraftEntity(31, 102, StatutAnnonce.Brouillon),
            DraftEntity(32, 102, StatutAnnonce.Brouillon),
            DraftEntity(33, 201, StatutAnnonce.Brouillon));
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);
        var modification = new ModificationBrouillonBien { TypeBienId = 1, TypeTransactionId = 1, Titre = "Par gestionnaire" };

        Assert.AreEqual(
            StatutModificationBrouillonBien.Modifie,
            await repository.UpdateDraftAsync("identity-manager-1", 31, modification, CancellationToken.None));
        Assert.AreEqual(
            StatutPublicationAnnonce.Publiee,
            await repository.PublishAsync("identity-manager-1", 31, DateTime.UtcNow, CancellationToken.None));
        Assert.AreEqual(
            StatutRetraitAnnonce.Retiree,
            await repository.WithdrawAsync("identity-manager-1", 31, CancellationToken.None));
        Assert.IsTrue(await repository.DeleteDraftAsync("identity-manager-1", 32, CancellationToken.None));

        // Un gestionnaire ne peut jamais agir sur l'annonce d'une autre agence.
        Assert.AreEqual(
            StatutModificationBrouillonBien.Interdit,
            await repository.UpdateDraftAsync("identity-manager-1", 33, modification, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<BienNonPossedeException>(
            () => repository.DeleteDraftAsync("identity-manager-1", 33, CancellationToken.None));
    }

    [TestMethod]
    public async Task CompletenessDataShouldIncludeContactAndPhotoCount()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        BienEntity entity = DraftEntity(11, 7, StatutAnnonce.Brouillon);
        entity.Titre = "Maison familiale";
        entity.Description = "Maison lumineuse avec jardin.";
        entity.Rue = "Rue des Vennes";
        entity.Numero = "42";
        entity.CodePostal = "4020";
        entity.Localite = "Liège";
        entity.Prix = 289000m;
        entity.SurfaceHab = 145m;
        entity.Images.Add(new ImageEntity
        {
            Chemin = "/images/maison.jpg",
            Ordre = 0,
            TexteAlternatif = "Façade"
        });
        context.Biens.Add(entity);
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        DonneesCompletudeBrouillon? data =
            await repository.GetDraftCompletenessDataAsync(
                "identity-owner",
                11,
                CancellationToken.None);

        Assert.IsNotNull(data);
        Assert.AreEqual("owner@example.com", data.EmailAnnonceur);
        Assert.AreEqual("+32 470 12 34 56", data.TelephoneAnnonceur);
        Assert.AreEqual(1, data.NombrePhotos);
        Assert.AreEqual(145m, data.SurfaceHabitable);
    }

    [TestMethod]
    public async Task CompletenessDataShouldHideAnotherUsersDraft()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.Biens.Add(DraftEntity(13, 8, StatutAnnonce.Brouillon));
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        DonneesCompletudeBrouillon? data =
            await repository.GetDraftCompletenessDataAsync(
                "identity-owner",
                13,
                CancellationToken.None);

        Assert.IsNull(data);
    }

    [TestMethod]
    public async Task PublishedBienShouldBeReturned()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.Biens.Add(DraftEntity(1, 7, StatutAnnonce.Publiee));
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        Bien bien = await repository.GetPublishedBienByIdAsync(
            1,
            CancellationToken.None);

        Assert.AreEqual(1, bien.Id);
        Assert.AreEqual(StatutAnnonce.Publiee, bien.StatutPublication);
        Assert.AreEqual(0, bien.CouvertureInternet.Count);
    }

    [TestMethod]
    public async Task PublishedBienShouldExposeOnlyDetectedNetworksWithStoredSpeeds()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        var entity = DraftEntity(1, 7, StatutAnnonce.Publiee);
        context.Biens.Add(entity);
        var verifiedAt = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        context.CouverturesInternetBiens.AddRange(
            new BienCouvertureInternetEntity
            {
                BienId = entity.Id, Operateur = "proximus", Statut = "couverture_detectee",
                TypeReseau = "FTTH/B", Technologie = "XGSPON", DescendantMinMbps = 1000m,
                MontantMinMbps = 25.5m, MontantMaxMbps = 50m, VerifieLeUtc = verifiedAt
            },
            new BienCouvertureInternetEntity
            {
                BienId = entity.Id, Operateur = "voo", Statut = "aucun_resultat",
                DescendantMinMbps = 100m, VerifieLeUtc = verifiedAt
            },
            new BienCouvertureInternetEntity
            {
                BienId = entity.Id, Operateur = "wyre", Statut = "couverture_detectee",
                VerifieLeUtc = verifiedAt
            });
        await context.SaveChangesAsync();

        Bien bien = await CreateRepository(context).GetPublishedBienByIdAsync(entity.Id, CancellationToken.None);

        Assert.AreEqual(1, bien.CouvertureInternet.Count);
        Assert.AreEqual(new CouvertureInternetBien("Proximus", "FTTH/B", "XGSPON", 1000m, null, 25.5m, 50m, verifiedAt),
            bien.CouvertureInternet[0]);
    }

    [TestMethod]
    [DataRow(StatutAnnonce.Brouillon)]
    [DataRow(StatutAnnonce.Retiree)]
    [DataRow(StatutAnnonce.RetireeParModeration)]
    public async Task UnpublishedBienShouldNotBeReturnedPublicly(
        StatutAnnonce statut)
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.Biens.Add(DraftEntity(2, 7, statut));
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(
            () => repository.GetPublishedBienByIdAsync(
                2,
                CancellationToken.None));
    }

    [TestMethod]
    public async Task UnrestrictedQueryShouldReturnDraftBien()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.Biens.Add(BienEntityWithStatus(3, StatutAnnonce.Brouillon));
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        Bien bien = await repository.GetBienByIdAsync(
            3,
            CancellationToken.None);

        Assert.AreEqual(3, bien.Id);
        Assert.AreEqual(StatutAnnonce.Brouillon, bien.StatutPublication);
    }

    [TestMethod]
    public async Task GetMyFavoritesShouldReturnAllPublishedFavoritesOnlyForCurrentUser()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);

        // Plus de 50 favoris pour vérifier l'absence de pagination.
        for (int id = 1; id <= 51; id++)
        {
            var bien = DraftEntity(id, 8, StatutAnnonce.Publiee);
            bien.Titre = $"Maison {id}";
            context.Biens.Add(bien);
            context.Favoris.Add(new FavoriEntity { UtilisateurId = 7, BienId = id });
        }

        context.Biens.AddRange(
            DraftEntity(52, 8, StatutAnnonce.Publiee),
            DraftEntity(53, 8, StatutAnnonce.Retiree),
            DraftEntity(54, 8, StatutAnnonce.Brouillon),
            DraftEntity(55, 8, StatutAnnonce.RetireeParModeration));
        context.Favoris.AddRange(
            new FavoriEntity { UtilisateurId = 8, BienId = 52 },
            new FavoriEntity { UtilisateurId = 8, BienId = 1 },
            new FavoriEntity { UtilisateurId = 7, BienId = 53 },
            new FavoriEntity { UtilisateurId = 7, BienId = 54 },
            new FavoriEntity { UtilisateurId = 7, BienId = 55 });
        await context.SaveChangesAsync();

        var repository = CreateRepository(context);
        var result = await repository.GetMyFavoritesAsync("identity-owner", CancellationToken.None);

        CollectionAssert.AreEqual(Enumerable.Range(1, 51).ToArray(),
            result.Select(b => b.Id).ToArray());
        Assert.AreEqual("Maison 1", result[0].Titre);
        Assert.AreEqual("Maison", result[0].TypeBien);
        Assert.AreEqual("Vente", result[0].TypeTransaction);
    }

    [TestMethod]
    public async Task GetMyFavoritesWithoutActiveNotaryAssociationShouldExcludeOnlyPendingAndAcceptedForCurrentUser()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.Users.Add(new ApplicationUser { Id = "identity-notary", Email = "notary@example.test" });
        context.Utilisateurs.Add(new UtilisateurEntity
        {
            Id = 9, IdentityUserId = "identity-notary", Nom = "Notaire", Prenom = "Test"
        });
        context.Notaries.Add(new NotaryEntity { UserId = 9, IsVerified = true });
        foreach (var status in new[] { NotaryAssociationStatuses.Pending, NotaryAssociationStatuses.Accepted,
                     NotaryAssociationStatuses.Refused, NotaryAssociationStatuses.Expired })
        {
            context.NotaryAssociationStatuses.Add(new NotaryAssociationStatusEntity
            {
                Id = status, Libelle = status.ToString()
            });
        }

        for (int id = 1; id <= 8; id++)
        {
            context.Biens.Add(DraftEntity(id, 8, id == 8 ? StatutAnnonce.Brouillon : StatutAnnonce.Publiee));
            if (id != 7)
                context.Favoris.Add(new FavoriEntity { UtilisateurId = 7, BienId = id });
        }
        context.Favoris.Add(new FavoriEntity { UtilisateurId = 8, BienId = 7 });
        context.NotaryAssociations.AddRange(
            Association(2, 7, NotaryAssociationStatuses.Pending),
            Association(3, 7, NotaryAssociationStatuses.Accepted),
            Association(4, 7, NotaryAssociationStatuses.Refused),
            Association(5, 7, NotaryAssociationStatuses.Expired),
            Association(6, 8, NotaryAssociationStatuses.Accepted),
            Association(3, 7, NotaryAssociationStatuses.Refused));
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var repository = CreateRepository(context);
        var eligible = await repository.GetMyFavoritesAsync("identity-owner", CancellationToken.None,
            withoutActiveNotaryAssociation: true);
        var all = await repository.GetMyFavoritesAsync("identity-owner", CancellationToken.None);

        CollectionAssert.AreEqual(new[] { 1, 4, 5, 6 }, eligible.Select(b => b.Id).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6 }, all.Select(b => b.Id).ToArray());

        static NotaryAssociationEntity Association(int bienId, int utilisateurId, int statusId) => new()
        {
            Id = Guid.NewGuid(), BienId = bienId, UtilisateurId = utilisateurId,
            NotaryId = 9, StatusId = statusId, SubmittedAtUtc = DateTime.UtcNow
        };
    }

    [TestMethod]
    public async Task GetMyFavoritesWithoutFavoritesShouldReturnEmptyList()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);

        var result = await CreateRepository(context)
            .GetMyFavoritesAsync("identity-owner", CancellationToken.None);

        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task GetMyFavoritesWithoutProfileShouldThrowUnauthorizedAccessException()
    {
        await using var context = CreateContext();
        var repository = CreateRepository(context);

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() =>
            repository.GetMyFavoritesAsync("unknown-user", CancellationToken.None));
    }

    [TestMethod]
    public async Task DefaultSearchShouldOrderByPublicationDateThenId()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);

        var ancienneDate =
            new DateTime(2026, 11, 10, 10, 0, 0, DateTimeKind.Utc);
        var dateRecente =
            new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);

        context.Biens.AddRange(
            BienEntityWithStatus(99, StatutAnnonce.Publiee, ancienneDate),
            BienEntityWithStatus(2, StatutAnnonce.Publiee, dateRecente),
            BienEntityWithStatus(5, StatutAnnonce.Publiee, dateRecente));

        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        ResultatRechercheBiens resultat = await repository.SearchAsync(
            new CriteresRechercheBiens(),
            CancellationToken.None);

        CollectionAssert.AreEqual(
            new[] { 5, 2, 99 },
            resultat.Biens.Select(b => b.Id).ToArray());
    }

    [TestMethod]
    [DataRow(false, 50.63, 5.57, true)]
    [DataRow(true, 50.63, 5.57, false)]
    [DataRow(false, null, null, false)]
    [DataRow(false, 50.63, null, false)]
    public async Task ExposeLaPositionPubliqueDansLaRechercheEtLeDetail(
        bool confidentielle, double? latitude, double? longitude, bool positionVisible)
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        var entity = BienEntityWithStatus(17, StatutAnnonce.Publiee);
        entity.EstAdresseConfidentielle = confidentielle;
        entity.AdresseLatitude = latitude;
        entity.AdresseLongitude = longitude;
        entity.Localite = "Slins";
        entity.CodePostal = "4450";
        context.Biens.Add(entity);
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        Bien bien = await repository.GetPublishedBienByIdAsync(entity.Id, CancellationToken.None);
        ResultatRechercheBiens recherche = await repository.SearchAsync(new CriteresRechercheBiens(), CancellationToken.None);
        PositionBien? attendue = positionVisible ? new(50.63, 5.57) : null;

        Assert.AreEqual(attendue, bien.ObtenirAdressePublique().Position);
        var resume = recherche.Biens.Single();
        Assert.AreEqual(attendue, resume.Position);
        Assert.AreEqual("wallonia", bien.Region);
        Assert.AreEqual("wallonia", resume.Region);
        PositionBien repereDeJuprelle = new(50.71535, 5.54627);
        Assert.AreEqual(positionVisible ? null : repereDeJuprelle, bien.PositionApproximative);
        if (!positionVisible)
            Assert.AreEqual(repereDeJuprelle, resume.PositionApproximative);
    }

    [TestMethod]
    [DataRow("Tervuren", "3080", null, "flanders")]
    [DataRow("Ixelles", "1050", null, "brussels")]
    [DataRow(null, null, "62060", "wallonia")]
    [DataRow("Saint-Nicolas", null, null, null)]
    public void AssocieLaRegionAuReferentielDesCommunes(
        string? localite, string? codePostal, string? codeIns, string? region)
    {
        Assert.AreEqual(region, ReferentielCommunes.TrouverRegion(codeIns, localite, codePostal));
    }

    [TestMethod]
    public async Task RechercheParDebitInternetFiltreAvantLeComptageEtLaPagination()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        var date = new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);
        context.Biens.AddRange(
            DraftEntity(11, 7, StatutAnnonce.Publiee),
            DraftEntity(12, 7, StatutAnnonce.Publiee),
            DraftEntity(13, 7, StatutAnnonce.Publiee),
            DraftEntity(14, 7, StatutAnnonce.Publiee),
            DraftEntity(15, 7, StatutAnnonce.Publiee),
            DraftEntity(16, 7, StatutAnnonce.Brouillon),
            DraftEntity(17, 7, StatutAnnonce.Publiee));
        context.CouverturesInternetBiens.AddRange(
            ReseauDetecte(11, "proximus", 100, 150),
            ReseauDetecte(12, "proximus", 99, 200),
            ReseauDetecte(12, "wyre", 120, 200),
            ReseauDetecte(13, "voo", 80, 200),
            new BienCouvertureInternetEntity
            {
                BienId = 15, Operateur = "voo", Statut = "aucun_resultat", VerifieLeUtc = date
            },
            ReseauDetecte(16, "proximus", 500, 1000),
            ReseauDetecte(17, "voo", null, 200));
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        var normal = await repository.SearchAsync(new CriteresRechercheBiens(), CancellationToken.None);
        Assert.AreEqual(6, normal.Total);
        Assert.IsTrue(normal.Biens.Any(b => b.Id == 14));

        var page1 = await repository.SearchAsync(
            new CriteresRechercheBiens { DebitInternetMinMbps = 100, TaillePage = 1 }, CancellationToken.None);
        var page2 = await repository.SearchAsync(
            new CriteresRechercheBiens { DebitInternetMinMbps = 100, TaillePage = 1, Page = 2 }, CancellationToken.None);
        Assert.AreEqual(2, page1.Total);
        Assert.AreEqual(2, page2.Total);
        Assert.AreEqual(12, page1.Biens.Single().Id);
        Assert.AreEqual(11, page2.Biens.Single().Id);

        var resultat120 = await repository.SearchAsync(
            new CriteresRechercheBiens { DebitInternetMinMbps = 120 }, CancellationToken.None);
        Assert.AreEqual(1, resultat120.Total);
        Assert.AreEqual(12, resultat120.Biens.Single().Id);

        BienCouvertureInternetEntity ReseauDetecte(int id, string operateur, decimal? min, decimal max) =>
            new()
            {
                BienId = id,
                Operateur = operateur,
                Statut = "couverture_detectee",
                DescendantMinMbps = min,
                DescendantMaxMbps = max,
                VerifieLeUtc = date
            };
    }

    [TestMethod]
    public async Task SearchShouldExcludeSoldProperties()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.EtatsVente.AddRange(
            new EtatVenteEntity { Id = 1, Libelle = EtatsCommerciauxBien.Disponible },
            new EtatVenteEntity { Id = 2, Libelle = EtatsCommerciauxBien.SousOption },
            new EtatVenteEntity { Id = 3, Libelle = EtatsCommerciauxBien.Vendu });

        var disponible = DraftEntity(21, 7, StatutAnnonce.Publiee);
        disponible.EtatVenteId = 1;
        var sousOption = DraftEntity(22, 7, StatutAnnonce.Publiee);
        sousOption.EtatVenteId = 2;
        var vendu = DraftEntity(23, 7, StatutAnnonce.Publiee);
        vendu.EtatVenteId = 3;

        context.Biens.AddRange(disponible, sousOption, vendu);
        await context.SaveChangesAsync();

        var resultat = await CreateRepository(context).SearchAsync(
            new CriteresRechercheBiens(),
            CancellationToken.None);

        Assert.AreEqual(2, resultat.Total);
        CollectionAssert.AreEquivalent(new[] { 21, 22 }, resultat.Biens.Select(b => b.Id).ToArray());
    }

    [TestMethod]
    public async Task MissingBienShouldBeRejected()
    {
        await using var context = CreateContext();
        var repository = CreateRepository(context);

        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(
            () => repository.GetBienByIdAsync(
                404,
                CancellationToken.None));
    }

    [TestMethod]
    public async Task RelatedDetailDataShouldBeLoadedAndMapped()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        var information = new InformationAnnexeEntity
        {
            Id = 1,
            Libelle = "Quartier calme"
        };
        var entity = DraftEntity(5, 7, StatutAnnonce.Publiee);
        entity.Images.Add(
            new ImageEntity
            {
                Bien = entity,
                BienId = entity.Id,
                Chemin = "/images/properties/demo/maison.png",
                Ordre = 0,
                TexteAlternatif = "Façade principale"
            });
        entity.Vues360.Add(
            new Vue360Entity
            {
                Bien = entity,
                BienId = entity.Id,
                Libelle = "Séjour",
                Chemin = "/images/properties/demo/360/sejour.jpg",
                Ordre = 0,
                TexteAlternatif = "Vue panoramique du séjour"
            });
        entity.InformationsAnnexes.Add(
            new BienInformationAnnexeEntity
            {
                Bien = entity,
                BienId = entity.Id,
                InformationAnnexe = information,
                InformationAnnexeId = information.Id
            });
        context.Biens.Add(entity);
        await context.SaveChangesAsync();
        var repository = CreateRepository(context);

        Bien bien = await repository.GetPublishedBienByIdAsync(
            5,
            CancellationToken.None);

        Assert.AreEqual("Maison", bien.TypeBien);
        Assert.AreEqual(1, bien.Images.Count);
        Assert.AreEqual(
            "/images/properties/demo/maison.png",
            bien.Images[0].Chemin);
        Assert.AreEqual(1, bien.Vues360.Count);
        Assert.AreEqual("Séjour", bien.Vues360[0].Libelle);
        Assert.AreEqual(
            "/images/properties/demo/360/sejour.jpg",
            bien.Vues360[0].Chemin);
        Assert.AreEqual(1, bien.InformationAnnexes.Count);
        Assert.AreEqual(
            "Quartier calme",
            bien.InformationAnnexes[0].Information);
    }
    
    [TestMethod]
    public async Task GetMyFavoritesShouldOrderByFavoriteDateDescending()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);

        for (int id = 1; id <= 5; id++)
        {
            context.Biens.Add(
                DraftEntity(id, 8, StatutAnnonce.Publiee));
        }

        var ancienneDate = new DateTime(
            2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

        var dateRecente = new DateTime(
            2026, 12, 13, 10, 0, 0, DateTimeKind.Utc);

        context.Favoris.AddRange(
            new FavoriEntity
            {
                UtilisateurId = 7,
                BienId = 1,
                DateAjoutUtc = ancienneDate
            },
            new FavoriEntity
            {
                UtilisateurId = 7,
                BienId = 2,
                DateAjoutUtc = dateRecente
            },
            new FavoriEntity
            {
                UtilisateurId = 7,
                BienId = 3,
                DateAjoutUtc = null
            },
            new FavoriEntity
            {
                UtilisateurId = 7,
                BienId = 4,
                DateAjoutUtc = dateRecente
            },
            new FavoriEntity
            {
                UtilisateurId = 7,
                BienId = 5,
                DateAjoutUtc = null
            });

        await context.SaveChangesAsync();

        var repository = CreateRepository(context);

        var result = await repository.GetMyFavoritesAsync(
            "identity-owner",
            CancellationToken.None);

        CollectionAssert.AreEqual(
            new[] { 2, 4, 1, 3, 5 },
            result.Select(b => b.Id).ToArray());
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private static BienRepository CreateRepository(
        ApplicationDbContext context)
    {
        return new BienRepository(
            context,
            NullLogger<BienRepository>.Instance);
    }

    private static BienEntity BienEntityWithStatus(
        int id,
        StatutAnnonce statut,
        DateTime? datePublication = null)
    {
        return new BienEntity
        {
            Id = id,
            Titre = $"Bien {id}",
            AnnonceurId = 7,
            TypeBienId = 1,
            TypeTransactionId = 1,
            StatutPublication = statut,
            DatePublication = statut == StatutAnnonce.Publiee
                ? datePublication
                    ?? new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc)
                : datePublication
        };
    }

    [TestMethod]
    public async Task SimilarListingsRankPublishedAvailableMatchesAndLimitToFour()
    {
        await using var context = CreateContext();
        await SeedDraftDependenciesAsync(context);
        context.TypesBien.Add(new TypeBienEntity { Id = 2, Libelle = "Appartement" });
        context.TypesTransaction.Add(new TypeTransactionEntity { Id = 2, Libelle = "Location" });
        context.EtatsVente.Add(new EtatVenteEntity { Id = 1, Libelle = EtatsCommerciauxBien.Vendu });

        BienEntity Listing(int id, decimal price, StatutAnnonce status = StatutAnnonce.Publiee)
        {
            var bien = DraftEntity(id, 7, status);
            bien.Localite = "Namur";
            bien.CodePostal = "5000";
            bien.Prix = price;
            bien.SurfaceHab = 120;
            bien.NbChambres = 3;
            return bien;
        }

        var confidential = Listing(2, 302000);
        confidential.EstAdresseConfidentielle = true;
        confidential.AdresseLatitude = 48.8;
        confidential.AdresseLongitude = 2.3;
        var sold = Listing(7, 300000);
        sold.EtatVenteId = 1;
        var rental = Listing(8, 300000);
        rental.TypeTransactionId = 2;
        var apartment = Listing(9, 300000);
        apartment.TypeBienId = 2;
        var tooFar = Listing(11, 300000);
        tooFar.Localite = "Brugge";
        tooFar.CodePostal = "8000";
        tooFar.AdresseLatitude = 51.21;
        tooFar.AdresseLongitude = 3.22;

        context.Biens.AddRange(Listing(1, 300000), confidential, Listing(3, 308000),
            Listing(4, 315000), Listing(5, 325000), Listing(6, 330000),
            sold, rental, apartment, Listing(10, 300000, StatutAnnonce.Brouillon), tooFar);
        await context.SaveChangesAsync();

        var repository = CreateRepository(context);
        var result = await repository.GetSimilarAsync(1, CancellationToken.None);

        CollectionAssert.AreEqual(new[] { 2, 3, 4, 5 }, result.Select(bien => bien.Id).ToArray());
        Assert.IsNull(result[0].Position);
        var alternatives = await repository.GetSimilarAsync(1, CancellationToken.None, sameTransactionOnly: true);
        CollectionAssert.AreEqual(new[] { 11, 9, 6, 5 }, alternatives.Select(bien => bien.Id).ToArray());
        var nextSimilar = await repository.GetSimilarAsync(1, CancellationToken.None, page: 2);
        CollectionAssert.AreEqual(new[] { 6 }, nextSimilar.Select(bien => bien.Id).ToArray());
        var nextAlternatives = await repository.GetSimilarAsync(1, CancellationToken.None, sameTransactionOnly: true, page: 2);
        CollectionAssert.AreEqual(new[] { 4, 3, 2 }, nextAlternatives.Select(bien => bien.Id).ToArray());
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() =>
            repository.GetSimilarAsync(10, CancellationToken.None));
    }

    private static async Task SeedDraftDependenciesAsync(
        ApplicationDbContext context)
    {
        context.Users.AddRange(
            new ApplicationUser
            {
                Id = "identity-owner",
                Email = "owner@example.com"
            },
            new ApplicationUser
            {
                Id = "identity-other",
                Email = "other@example.com"
            });
        context.Utilisateurs.AddRange(
            new UtilisateurEntity
            {
                Id = 7,
                IdentityUserId = "identity-owner",
                Nom = "Propriétaire",
                Prenom = "Léa",
                Telephone = "+32 470 12 34 56"
            },
            new UtilisateurEntity
            {
                Id = 8,
                IdentityUserId = "identity-other",
                Nom = "Autre",
                Prenom = "Noah"
            });
        context.TypesBien.Add(new TypeBienEntity
        {
            Id = 1,
            Libelle = "Maison"
        });
        context.TypesTransaction.Add(new TypeTransactionEntity
        {
            Id = 1,
            Libelle = "Vente"
        });
        await context.SaveChangesAsync();
    }

    private static async Task SeedAgencyAgentsAsync(ApplicationDbContext context)
    {
        context.Roles.AddRange(
            new IdentityRole(RoleNames.AgentGestionnaire) { Id = "role-manager" },
            new IdentityRole(RoleNames.AgentImmobilier) { Id = "role-agent" });
        context.Users.AddRange(
            new ApplicationUser { Id = "identity-manager-1", Email = "manager1@example.test" },
            new ApplicationUser { Id = "identity-agent-1", Email = "agent1@example.test" },
            new ApplicationUser { Id = "identity-agent-2", Email = "agent2@example.test" },
            new ApplicationUser { Id = "identity-other-agency", Email = "other@example.test" });
        context.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = 100, IdentityUserId = "identity-manager-1", AgenceId = 1, Prenom = "Noah", Nom = "Lambert" },
            new UtilisateurEntity { Id = 101, IdentityUserId = "identity-agent-1", AgenceId = 1, Prenom = "Julien", Nom = "Masset" },
            new UtilisateurEntity { Id = 102, IdentityUserId = "identity-agent-2", AgenceId = 1, Prenom = "Claire", Nom = "Renard" },
            new UtilisateurEntity { Id = 201, IdentityUserId = "identity-other-agency", AgenceId = 2, Prenom = "Paul", Nom = "Martin" });
        context.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = "identity-manager-1", RoleId = "role-manager" },
            new IdentityUserRole<string> { UserId = "identity-agent-1", RoleId = "role-agent" },
            new IdentityUserRole<string> { UserId = "identity-agent-2", RoleId = "role-agent" },
            new IdentityUserRole<string> { UserId = "identity-other-agency", RoleId = "role-agent" });
        context.TypesBien.Add(new TypeBienEntity { Id = 1, Libelle = "Maison" });
        context.TypesTransaction.Add(new TypeTransactionEntity { Id = 1, Libelle = "Vente" });
        await context.SaveChangesAsync();
    }

    private static BienEntity DraftEntity(
        int id,
        int annonceurId,
        StatutAnnonce statut)
    {
        return new BienEntity
        {
            Id = id,
            AnnonceurId = annonceurId,
            TypeBienId = 1,
            TypeTransactionId = 1,
            StatutPublication = statut,
            DatePublication = statut == StatutAnnonce.Publiee
                ? new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc)
                : null
        };
    }
}
