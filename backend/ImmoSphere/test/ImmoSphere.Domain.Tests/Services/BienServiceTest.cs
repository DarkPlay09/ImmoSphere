using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class BienServiceTest
{
    [TestMethod]
    public async Task CreateDraftShouldDelegateValidatedValuesToRepository()
    {
        var repository = new StubBienRepository(new Bien());
        var service = new BienService(repository);
        using var cancellation = new CancellationTokenSource();

        ResultatCreationBrouillonBien result =
            await service.CreateDraftAsync(
                "identity-user-42",
                3,
                5,
                cancellation.Token);

        Assert.AreEqual(StatutCreationBrouillonBien.Cree, result.Statut);
        Assert.AreEqual(101, result.BienId);
        Assert.AreEqual(1, repository.CreateDraftCallCount);
        Assert.AreEqual("identity-user-42", repository.ReceivedIdentityUserId);
        Assert.AreEqual(3, repository.ReceivedTypeBienId);
        Assert.AreEqual(5, repository.ReceivedTypeTransactionId);
        Assert.AreEqual(cancellation.Token, repository.ReceivedToken);
    }

    [TestMethod]
    [DataRow(0, 1)]
    [DataRow(-1, 1)]
    [DataRow(1, 0)]
    [DataRow(1, -1)]
    public async Task CreateDraftShouldRejectInvalidIdentifiers(
        int typeBienId,
        int typeTransactionId)
    {
        var repository = new StubBienRepository(new Bien());
        var service = new BienService(repository);

        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(
            () => service.CreateDraftAsync(
                "identity-user-42",
                typeBienId,
                typeTransactionId,
                CancellationToken.None));

        Assert.AreEqual(0, repository.CreateDraftCallCount);
    }

    [TestMethod]
    public async Task UpdateDraftShouldRejectNonPositivePrice()
    {
        var repository = new StubBienRepository(new Bien());
        var service = new BienService(repository);

        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(
            () => service.UpdateDraftAsync(
                "identity-user-42",
                12,
                new ModificationBrouillonBien
                {
                    TypeBienId = 1,
                    TypeTransactionId = 1,
                    Prix = 0
                },
                CancellationToken.None));

        Assert.AreEqual(0, repository.UpdateDraftCallCount);
    }

    [TestMethod]
    public async Task UpdateDraftShouldAcceptNegativeEnergyConsumption()
    {
        var repository = new StubBienRepository(new Bien());
        var service = new BienService(repository);

        await service.UpdateDraftAsync(
            "identity-user-42",
            12,
            new ModificationBrouillonBien
            {
                TypeBienId = 1,
                TypeTransactionId = 1,
                ConsommationEnergie = -1
            },
            CancellationToken.None);

        Assert.AreEqual(1, repository.UpdateDraftCallCount);
    }

    [TestMethod]
    public async Task DraftOperationsShouldDelegateIdentityAndIdentifier()
    {
        var repository = new StubBienRepository(new Bien());
        var service = new BienService(repository);

        BrouillonBienDetail? detail = await service.GetDraftAsync(
            "identity-user-42",
            12,
            CancellationToken.None);
        bool deleted = await service.DeleteDraftAsync(
            "identity-user-42",
            12,
            CancellationToken.None);

        Assert.IsNotNull(detail);
        Assert.IsTrue(deleted);
        Assert.AreEqual(2, repository.DraftReadDeleteCallCount);
        Assert.AreEqual("identity-user-42", repository.ReceivedIdentityUserId);
        Assert.AreEqual(12, repository.ReceivedId);
    }

    [TestMethod]
    public async Task CompleteDraftShouldReturnNoMissingFields()
    {
        var repository = new StubBienRepository(new Bien())
        {
            CompletenessData = CompleteDraftData()
        };
        var service = new BienService(repository);

        ResultatCompletudeBrouillon? result =
            await service.GetDraftCompletenessAsync(
                "identity-user-42",
                12,
                CancellationToken.None);

        Assert.IsNotNull(result);
        Assert.IsTrue(result.EstComplet);
        Assert.AreEqual(0, result.ChampsManquants.Count);
    }

    [TestMethod]
    public async Task IncompleteDraftShouldReturnStableMissingFieldCodes()
    {
        var repository = new StubBienRepository(new Bien())
        {
            CompletenessData = new DonneesCompletudeBrouillon
            {
                TypeBienId = 1,
                TypeTransactionId = 1,
                EmailAnnonceur = "invalid-email",
                TelephoneAnnonceur = null
            }
        };
        var service = new BienService(repository);

        ResultatCompletudeBrouillon? result =
            await service.GetDraftCompletenessAsync(
                "identity-user-42",
                12,
                CancellationToken.None);

        Assert.IsNotNull(result);
        Assert.IsFalse(result.EstComplet);
        CollectionAssert.Contains(
            result.ChampsManquants.ToList(),
            ChampsCompletudeBrouillon.Titre);
        CollectionAssert.Contains(
            result.ChampsManquants.ToList(),
            ChampsCompletudeBrouillon.Surface);
        CollectionAssert.Contains(
            result.ChampsManquants.ToList(),
            ChampsCompletudeBrouillon.Contact);
        CollectionAssert.Contains(
            result.ChampsManquants.ToList(),
            ChampsCompletudeBrouillon.Photos);
    }

    [TestMethod]
    [DataRow("owner@example.com", null)]
    [DataRow(null, "+32 470 12 34 56")]
    public async Task DraftShouldRequireEmailOrPhoneButNotBoth(string? email, string? telephone)
    {
        DonneesCompletudeBrouillon complete = CompleteDraftData();
        var repository = new StubBienRepository(new Bien())
        {
            CompletenessData = new DonneesCompletudeBrouillon
            {
                TypeBienId = complete.TypeBienId,
                TypeTransactionId = complete.TypeTransactionId,
                Titre = complete.Titre,
                Description = complete.Description,
                Rue = complete.Rue,
                Numero = complete.Numero,
                CodePostal = complete.CodePostal,
                Localite = complete.Localite,
                Prix = complete.Prix,
                SurfaceHabitable = complete.SurfaceHabitable,
                SurfaceTerrain = complete.SurfaceTerrain,
                EmailAnnonceur = email,
                TelephoneAnnonceur = telephone,
                NombrePhotos = complete.NombrePhotos
            }
        };

        ResultatCompletudeBrouillon? result = await new BienService(repository)
            .GetDraftCompletenessAsync("identity-user-42", 12, CancellationToken.None);

        Assert.IsNotNull(result);
        Assert.IsTrue(result.EstComplet);
        CollectionAssert.DoesNotContain(result.ChampsManquants.ToList(), ChampsCompletudeBrouillon.Contact);
    }

    [TestMethod]
    public async Task DraftWithoutPebShouldNotRequireHeatingType()
    {
        var repository = new StubBienRepository(new Bien())
        {
            CompletenessData = CompleteDraftData()
        };

        ResultatCompletudeBrouillon? result = await new BienService(repository)
            .GetDraftCompletenessAsync("identity-user-42", 12, CancellationToken.None);

        Assert.IsNotNull(result);
        Assert.IsTrue(result.EstComplet);
        CollectionAssert.DoesNotContain(
            result.ChampsManquants.ToList(),
            ChampsCompletudeBrouillon.TypeChauffage);
    }

    [TestMethod]
    public async Task DraftWithPebShouldRequireHeatingType()
    {
        DonneesCompletudeBrouillon complete = CompleteDraftData();
        var repository = new StubBienRepository(new Bien())
        {
            CompletenessData = new DonneesCompletudeBrouillon
            {
                TypeBienId = complete.TypeBienId,
                TypeTransactionId = complete.TypeTransactionId,
                Titre = complete.Titre,
                Description = complete.Description,
                Rue = complete.Rue,
                Numero = complete.Numero,
                CodePostal = complete.CodePostal,
                Localite = complete.Localite,
                Prix = complete.Prix,
                SurfaceHabitable = complete.SurfaceHabitable,
                ConsommationEnergie = 142m,
                EmailAnnonceur = complete.EmailAnnonceur,
                NombrePhotos = complete.NombrePhotos
            }
        };

        ResultatCompletudeBrouillon? result = await new BienService(repository)
            .GetDraftCompletenessAsync("identity-user-42", 12, CancellationToken.None);

        Assert.IsNotNull(result);
        Assert.IsFalse(result.EstComplet);
        CollectionAssert.Contains(
            result.ChampsManquants.ToList(),
            ChampsCompletudeBrouillon.TypeChauffage);
    }

    [TestMethod]
    public async Task CreateDraftShouldRejectWhenParticularFreeQuotaOfTwoIsReached()
    {
        var repository = new StubBienRepository(new Bien())
        {
            QuotaData = new DonneesQuotaCreationAnnonce(false, 2, null)
        };
        var service = new BienService(
            repository,
            TimeProvider.System,
            new ConfigurationAnnonces());

        ResultatCreationBrouillonBien result = await service.CreateDraftAsync(
            "identity-user-42",
            1,
            1,
            CancellationToken.None);

        Assert.AreEqual(StatutCreationBrouillonBien.QuotaAtteint, result.Statut);
        Assert.AreEqual(2, result.Limite);
        Assert.AreEqual(2, result.NombreActuel);
        Assert.AreEqual(0, repository.CreateDraftCallCount);
    }

    [TestMethod]
    public async Task PublishShouldRejectIncompleteDraftWithoutChangingState()
    {
        var repository = new StubBienRepository(new Bien())
        {
            CompletenessData = new DonneesCompletudeBrouillon()
        };
        var service = new BienService(repository);

        ResultatPublicationAnnonce result = await service.PublishAsync(
            "identity-user-42",
            12,
            CancellationToken.None);

        Assert.AreEqual(StatutPublicationAnnonce.Incomplete, result.Statut);
        Assert.IsNotNull(result.ChampsManquants);
        Assert.AreEqual(0, repository.PublishCallCount);
    }

    [TestMethod]
    public async Task PublishShouldChangeStateWhenDraftIsComplete()
    {
        var repository = new StubBienRepository(new Bien())
        {
            CompletenessData = CompleteDraftData()
        };
        var service = new BienService(repository);

        ResultatPublicationAnnonce result = await service.PublishAsync(
            "identity-user-42",
            12,
            CancellationToken.None);

        Assert.AreEqual(StatutPublicationAnnonce.Publiee, result.Statut);
        Assert.AreEqual(1, repository.PublishCallCount);
    }

    [TestMethod]
    [DataRow(true, 2, DisplayName = "agence gratuite à la limite de 2")]
    [DataRow(true, 5, DisplayName = "agence gratuite dépassant la limite après résiliation")]
    [DataRow(false, 2, DisplayName = "particulier gratuit à la limite de 2")]
    public async Task PublishShouldBeRefusedAtThirdListingWithoutActivePremium(bool estMembreAgence, int publiees)
    {
        var repository = new StubBienRepository(new Bien())
        {
            CompletenessData = CompleteDraftData(),
            PublicationQuotaData = new DonneesQuotaPublicationAnnonce(estMembreAgence, publiees, null),
        };
        var service = new BienService(repository, TimeProvider.System, new ConfigurationAnnonces());

        ResultatPublicationAnnonce result = await service.PublishAsync("identity-user-42", 7, CancellationToken.None);

        Assert.AreEqual(StatutPublicationAnnonce.QuotaAtteint, result.Statut);
        Assert.AreEqual(2, result.Limite);
        Assert.AreEqual(publiees, result.NombreActuel);
        Assert.AreEqual(0, repository.PublishCallCount);
    }

    [TestMethod]
    [DataRow(true, "Premium", 25, DisplayName = "agence Premium illimitée")]
    [DataRow(true, "Premium (démo)", 25, DisplayName = "agence Premium démo conservée valide")]
    [DataRow(false, "Premium", 10, DisplayName = "particulier Premium illimité")]
    public async Task PublishShouldBeUnlimitedWithActivePremiumForAgencyAndParticular(
        bool estMembreAgence,
        string nomFormule,
        int publiees)
    {
        var repository = new StubBienRepository(new Bien())
        {
            CompletenessData = CompleteDraftData(),
            PublicationQuotaData = new DonneesQuotaPublicationAnnonce(estMembreAgence, publiees, nomFormule),
        };
        var service = new BienService(repository, TimeProvider.System, new ConfigurationAnnonces());

        ResultatPublicationAnnonce result = await service.PublishAsync("identity-user-42", 7, CancellationToken.None);

        Assert.AreEqual(StatutPublicationAnnonce.Publiee, result.Statut);
        Assert.AreEqual(1, repository.PublishCallCount);
    }

    [TestMethod]
    public async Task PublishShouldBeAllowedBelowFreeLimitOfTwo()
    {
        var repository = new StubBienRepository(new Bien())
        {
            CompletenessData = CompleteDraftData(),
            PublicationQuotaData = new DonneesQuotaPublicationAnnonce(true, 1, null),
        };
        var service = new BienService(repository, TimeProvider.System, new ConfigurationAnnonces());

        ResultatPublicationAnnonce result = await service.PublishAsync("identity-user-42", 7, CancellationToken.None);

        Assert.AreEqual(StatutPublicationAnnonce.Publiee, result.Statut);
        Assert.AreEqual(1, repository.PublishCallCount);
    }

    [TestMethod]
    public async Task PublishShouldCheckCompletenessBeforeTheQuota()
    {
        var repository = new StubBienRepository(new Bien())
        {
            CompletenessData = new DonneesCompletudeBrouillon(),
            PublicationQuotaData = new DonneesQuotaPublicationAnnonce(true, 99, null),
        };
        var service = new BienService(repository, TimeProvider.System, new ConfigurationAnnonces());

        ResultatPublicationAnnonce result = await service.PublishAsync("identity-user-42", 7, CancellationToken.None);

        Assert.AreEqual(StatutPublicationAnnonce.Incomplete, result.Statut);
    }

    private static DonneesCompletudeBrouillon CompleteDraftData()
    {
        return new DonneesCompletudeBrouillon
        {
            TypeBienId = 1,
            TypeTransactionId = 1,
            Titre = "Maison familiale",
            Description = "Maison lumineuse avec jardin.",
            Rue = "Rue des Vennes",
            Numero = "42",
            CodePostal = "4020",
            Localite = "Liège",
            Prix = 289000m,
            SurfaceHabitable = 145m,
            EmailAnnonceur = "owner@example.com",
            TelephoneAnnonceur = "+32 470 12 34 56",
            NombrePhotos = 1
        };
    }

    [TestMethod]
    public async Task GetBienByIdShouldUseUnrestrictedRepositoryMethod()
    {
        var expectedBien = new Bien { Id = 42 };
        var repository = new StubBienRepository(expectedBien);
        var service = new BienService(repository);
        using var cancellation = new CancellationTokenSource();

        Bien result = await service.GetBienByIdAsync(
            42,
            cancellation.Token);

        Assert.AreSame(expectedBien, result);
        Assert.AreEqual(1, repository.UnrestrictedCallCount);
        Assert.AreEqual(0, repository.PublishedCallCount);
        Assert.AreEqual(42, repository.ReceivedId);
        Assert.AreEqual(cancellation.Token, repository.ReceivedToken);
    }

    [TestMethod]
    public async Task GetPublishedBienByIdShouldUsePublishedRepositoryMethod()
    {
        var expectedBien = new Bien { Id = 84 };
        var repository = new StubBienRepository(expectedBien);
        var service = new BienService(repository);
        using var cancellation = new CancellationTokenSource();

        Bien result = await service.GetPublishedBienByIdAsync(
            84,
            cancellation.Token);

        Assert.AreSame(expectedBien, result);
        Assert.AreEqual(0, repository.UnrestrictedCallCount);
        Assert.AreEqual(1, repository.PublishedCallCount);
        Assert.AreEqual(84, repository.ReceivedId);
        Assert.AreEqual(cancellation.Token, repository.ReceivedToken);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task GetMyFavoritesShouldDelegateToRepository(bool withoutActiveNotaryAssociation)
    {
        var repository = new StubBienRepository(new Bien());
        var service = new BienService(repository);
        using var cancellation = new CancellationTokenSource();

        var result = await service.GetMyFavoritesAsync("identity-user-42", cancellation.Token, withoutActiveNotaryAssociation);

        Assert.AreEqual(18, result.Single().Id);
        Assert.AreEqual(withoutActiveNotaryAssociation, repository.ReceivedWithoutActiveNotaryAssociation);
        Assert.AreEqual("identity-user-42", repository.ReceivedIdentityUserId);
        Assert.AreEqual(cancellation.Token, repository.ReceivedToken);
    }

    private sealed class StubBienRepository : IBienRepository
    {
        private readonly Bien _bien;

        public StubBienRepository(Bien bien)
        {
            _bien = bien;
        }

        public int UnrestrictedCallCount { get; private set; }

        public int PublishedCallCount { get; private set; }

        public int CreateDraftCallCount { get; private set; }

        public int UpdateDraftCallCount { get; private set; }

        public int DraftReadDeleteCallCount { get; private set; }

        public int PublishCallCount { get; private set; }

        public string? ReceivedIdentityUserId { get; private set; }

        public int ReceivedTypeBienId { get; private set; }

        public int ReceivedTypeTransactionId { get; private set; }

        public DonneesCompletudeBrouillon? CompletenessData { get; set; }

        public DonneesQuotaCreationAnnonce? QuotaData { get; set; } =
            new(false, 0, null);

        public DonneesQuotaPublicationAnnonce? PublicationQuotaData { get; set; } =
            new(false, 0, null);

        public int ReceivedId { get; private set; }

        public CancellationToken ReceivedToken { get; private set; }

        public Task<ResultatCreationBrouillonBien> CreateDraftAsync(
            string identityUserId,
            int typeBienId,
            int typeTransactionId,
            CancellationToken cancellationToken)
        {
            CreateDraftCallCount++;
            ReceivedIdentityUserId = identityUserId;
            ReceivedTypeBienId = typeBienId;
            ReceivedTypeTransactionId = typeTransactionId;
            ReceivedToken = cancellationToken;

            return Task.FromResult(
                new ResultatCreationBrouillonBien(
                    StatutCreationBrouillonBien.Cree,
                    101));
        }

        public Task<DonneesQuotaCreationAnnonce?> GetCreationQuotaDataAsync(
            string identityUserId,
            DateOnly currentDate,
            CancellationToken cancellationToken)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedToken = cancellationToken;
            return Task.FromResult(QuotaData);
        }

        public Task<DonneesQuotaPublicationAnnonce?> GetPublicationQuotaDataAsync(
            string identityUserId,
            DateOnly currentDate,
            CancellationToken cancellationToken) =>
            Task.FromResult(PublicationQuotaData);

        public Task<IReadOnlyList<BrouillonBienResume>> GetMyDraftsAsync(
            string identityUserId,
            CancellationToken cancellationToken)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedToken = cancellationToken;
            return Task.FromResult<IReadOnlyList<BrouillonBienResume>>([]);
        }

        public Task<BrouillonBienDetail?> GetDraftAsync(
            string identityUserId,
            int bienId,
            CancellationToken cancellationToken)
        {
            DraftReadDeleteCallCount++;
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            return Task.FromResult<BrouillonBienDetail?>(
                new BrouillonBienDetail { Id = bienId });
        }

        public Task<StatutModificationBrouillonBien> UpdateDraftAsync(
            string identityUserId,
            int bienId,
            ModificationBrouillonBien modification,
            CancellationToken cancellationToken)
        {
            UpdateDraftCallCount++;
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            return Task.FromResult(
                StatutModificationBrouillonBien.Modifie);
        }

        public Task<bool> DeleteListingAsync(
            string identityUserId,
            int bienId,
            CancellationToken cancellationToken) =>
            DeleteDraftAsync(identityUserId, bienId, cancellationToken);

        public Task<bool> DeleteDraftAsync(
            string identityUserId,
            int bienId,
            CancellationToken cancellationToken)
        {
            DraftReadDeleteCallCount++;
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            return Task.FromResult(true);
        }

        public Task<DonneesCompletudeBrouillon?>
            GetDraftCompletenessDataAsync(
                string identityUserId,
                int bienId,
                CancellationToken cancellationToken)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            return Task.FromResult(CompletenessData);
        }

        public Task<DonneesCompletudeBrouillon?>
            GetPublicationCompletenessDataAsync(
                string identityUserId,
                int bienId,
                CancellationToken cancellationToken)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            return Task.FromResult(CompletenessData);
        }

        public Task<StatutPublicationAnnonce> PublishAsync(
            string identityUserId,
            int bienId,
            DateTime publicationDateUtc,
            CancellationToken cancellationToken)
        {
            PublishCallCount++;
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            return Task.FromResult(StatutPublicationAnnonce.Publiee);
        }

        public Task<StatutRetraitAnnonce> WithdrawAsync(
            string identityUserId,
            int bienId,
            CancellationToken cancellationToken)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            return Task.FromResult(StatutRetraitAnnonce.Retiree);
        }

        public Task<Bien> GetBienByIdAsync(
            int id,
            CancellationToken cancellationToken)
        {
            UnrestrictedCallCount++;
            ReceivedId = id;
            ReceivedToken = cancellationToken;
            return Task.FromResult(_bien);
        }

        public Task<Bien> GetPublishedBienByIdAsync(
            int id,
            CancellationToken cancellationToken)
        {
            PublishedCallCount++;
            ReceivedId = id;
            ReceivedToken = cancellationToken;
            return Task.FromResult(_bien);
        }

        public bool ReceivedWithoutActiveNotaryAssociation { get; private set; }

        public Task<IReadOnlyList<BienRechercheResume>> GetMyFavoritesAsync(
            string identityUserId,
            CancellationToken cancellationToken,
            bool withoutActiveNotaryAssociation = false)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedToken = cancellationToken;
            ReceivedWithoutActiveNotaryAssociation = withoutActiveNotaryAssociation;
            return Task.FromResult<IReadOnlyList<BienRechercheResume>>(
                [new BienRechercheResume { Id = 18 }]);
        }

        public Task<IReadOnlyList<BienRechercheResume>> GetSimilarAsync(int id, CancellationToken cancellationToken, bool sameTransactionOnly = false, int? page = null) =>
            Task.FromResult<IReadOnlyList<BienRechercheResume>>([]);

        public Task<ResultatRechercheBiens> SearchAsync(CriteresRechercheBiens criteres, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}
