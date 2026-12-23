using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.Biens;
using ImmoSphere.Api.Errors;
using ImmoSphere.Api.Services;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Connectivity;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class BienControllerTest
{
    [TestMethod]
    public async Task CreateDraftShouldReturnCreatedWithServerStatus()
    {
        var service = new StubBienService(
            new Bien(),
            new ResultatCreationBrouillonBien(
                StatutCreationBrouillonBien.Cree,
                73));
        var controller = ControllerWithIdentity(service, "identity-user-42");
        using var cancellation = new CancellationTokenSource();

        IActionResult action = await controller.CreateDraftAsync(
            new CreationBrouillonBienRequestDto
            {
                TypeBienId = 3,
                TypeTransactionId = 5
            },
            cancellation.Token);

        var created = action as ObjectResult;
        Assert.IsNotNull(created);
        Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);
        var response = created.Value as CreationBrouillonBienResponseDto;
        Assert.IsNotNull(response);
        Assert.AreEqual(73, response.Id);
        Assert.AreEqual("Brouillon", response.StatutPublication);
        Assert.AreEqual("identity-user-42", service.ReceivedIdentityUserId);
        Assert.AreEqual(3, service.ReceivedTypeBienId);
        Assert.AreEqual(5, service.ReceivedTypeTransactionId);
        Assert.AreEqual(cancellation.Token, service.ReceivedToken);
    }

    [TestMethod]
    public async Task CreateDraftWithoutIdentityShouldReturnUnauthorized()
    {
        var service = new StubBienService(new Bien());
        var controller = ControllerWithIdentity(service, null);

        IActionResult action = await controller.CreateDraftAsync(
            new CreationBrouillonBienRequestDto
            {
                TypeBienId = 1,
                TypeTransactionId = 1
            },
            CancellationToken.None);

        Assert.IsInstanceOfType<UnauthorizedObjectResult>(action);
        Assert.AreEqual(0, service.CreateDraftCallCount);
    }

    [TestMethod]
    [DataRow(StatutCreationBrouillonBien.UtilisateurIntrouvable, 403)]
    [DataRow(StatutCreationBrouillonBien.TypeBienIntrouvable, 404)]
    [DataRow(StatutCreationBrouillonBien.TypeTransactionIntrouvable, 404)]
    [DataRow(StatutCreationBrouillonBien.QuotaAtteint, 409)]
    public async Task CreateDraftShouldMapFailureResult(
        StatutCreationBrouillonBien statut,
        int expectedStatusCode)
    {
        var service = new StubBienService(
            new Bien(),
            new ResultatCreationBrouillonBien(statut));
        var controller = ControllerWithIdentity(service, "identity-user-42");

        IActionResult action = await controller.CreateDraftAsync(
            new CreationBrouillonBienRequestDto
            {
                TypeBienId = 1,
                TypeTransactionId = 1
            },
            CancellationToken.None);

        var result = action as ObjectResult;
        Assert.IsNotNull(result);
        Assert.AreEqual(expectedStatusCode, result.StatusCode);
    }

    [TestMethod]
    public async Task PublishShouldReturnPublishedStatus()
    {
        var service = new StubBienService(new Bien());
        var controller = ControllerWithIdentity(service, "identity-user-42");
        using var provider = new ServiceCollection().BuildServiceProvider();
        using var verification = new VerificationCouvertureApresPublication(
            provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<VerificationCouvertureApresPublication>.Instance);

        IActionResult action = await controller.PublishAsync(
            12,
            verification,
            CancellationToken.None);

        var ok = action as OkObjectResult;
        Assert.IsNotNull(ok);
        Assert.AreEqual(12, service.ReceivedId);
        Assert.AreEqual("identity-user-42", service.ReceivedIdentityUserId);
    }

    // I2 : publication refusée au-delà de la limite de la formule, avec un code stable et la limite.
    [TestMethod]
    public async Task PublishOverTheQuotaShouldReturnConflictWithStableCodeLimitAndCurrentCount()
    {
        var service = new StubBienService(new Bien())
        {
            PublishResult = new ResultatPublicationAnnonce(StatutPublicationAnnonce.QuotaAtteint, Limite: 2, NombreActuel: 2),
        };
        var controller = ControllerWithIdentity(service, "identity-user-42");
        using var provider = new ServiceCollection().BuildServiceProvider();
        using var verification = new VerificationCouvertureApresPublication(
            provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<VerificationCouvertureApresPublication>.Instance);

        IActionResult action = await controller.PublishAsync(12, verification, CancellationToken.None);

        var conflict = action as ConflictObjectResult;
        Assert.IsNotNull(conflict);
        string json = System.Text.Json.JsonSerializer.Serialize(conflict.Value);
        StringAssert.Contains(json, "\"code\":\"advertisement_quota_reached\"");
        StringAssert.Contains(json, "\"limite\":2");
        StringAssert.Contains(json, "\"actuel\":2");
    }

    [TestMethod]
    public async Task WithdrawShouldReturnNoContent()
    {
        var service = new StubBienService(new Bien());
        var controller = ControllerWithIdentity(service, "identity-user-42");

        IActionResult action = await controller.WithdrawAsync(
            12,
            CancellationToken.None);

        Assert.IsInstanceOfType<NoContentResult>(action);
        Assert.AreEqual(12, service.ReceivedId);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task GetMyFavoritesShouldReturnMappedPropertiesForCurrentUser(bool withoutActiveNotaryAssociation)
    {
        var service = new StubBienService(new Bien())
        {
            Favorites = [new BienRechercheResume
            {
                Id = 18, Titre = "Maison", Prix = 250000m,
                Localite = "Liège", ImagePrincipale = "/maison.jpg"
            }]
        };
        var controller = ControllerWithIdentity(service, "identity-user-42");
        using var cancellation = new CancellationTokenSource();

        var result = await controller.GetMyFavoritesAsync(cancellation.Token, withoutActiveNotaryAssociation);

        var ok = result as OkObjectResult;
        Assert.IsNotNull(ok);
        var favorites = ok.Value as BienRechercheItemResponseDto[];
        Assert.IsNotNull(favorites);
        var favorite = favorites.Single();
        Assert.AreEqual(18, favorite.Id);
        Assert.AreEqual("Maison", favorite.Titre);
        Assert.AreEqual<decimal?>(250000m, favorite.Prix);
        Assert.AreEqual("Liège", favorite.Localite);
        Assert.AreEqual("/maison.jpg", favorite.ImagePrincipale);
        Assert.AreEqual(withoutActiveNotaryAssociation, service.ReceivedWithoutActiveNotaryAssociation);
        Assert.AreEqual("identity-user-42", service.ReceivedIdentityUserId);
        Assert.AreEqual(cancellation.Token, service.ReceivedToken);
    }

    [TestMethod]
    public async Task GetMyFavoritesWithoutFavoritesShouldReturnEmptyArray()
    {
        var controller = ControllerWithIdentity(
            new StubBienService(new Bien()), "identity-user-42");

        var result = await controller.GetMyFavoritesAsync(CancellationToken.None);

        var ok = result as OkObjectResult;
        Assert.IsNotNull(ok);
        var favorites = ok.Value as BienRechercheItemResponseDto[];
        Assert.IsNotNull(favorites);
        Assert.AreEqual(0, favorites.Length);
    }

    [TestMethod]
    public async Task GetMyFavoritesWithoutIdentityShouldReturnUnauthorized()
    {
        var service = new StubBienService(new Bien());
        var controller = ControllerWithIdentity(service, null);

        var result = await controller.GetMyFavoritesAsync(CancellationToken.None);

        Assert.IsInstanceOfType<UnauthorizedObjectResult>(result);
        Assert.IsNull(service.ReceivedIdentityUserId);
    }

    [TestMethod]
    public async Task GetMyFavoritesWithoutProfileShouldReturnForbidden()
    {
        var service = new StubBienService(new Bien())
        {
            FavoritesException = new UnauthorizedAccessException("Aucun profil utilisateur.")
        };
        var controller = ControllerWithIdentity(service, "identity-user-42");

        var result = await controller.GetMyFavoritesAsync(CancellationToken.None);

        var forbidden = result as ObjectResult;
        Assert.IsNotNull(forbidden);
        Assert.AreEqual(403, forbidden.StatusCode);
    }

    [TestMethod]
    public async Task GetMyDraftsShouldReturnOnlyServiceDrafts()
    {
        var service = new StubBienService(new Bien());
        var controller = ControllerWithIdentity(service, "identity-user-42");

        IActionResult action = await controller.GetMyDraftsAsync(
            CancellationToken.None);

        var ok = action as OkObjectResult;
        Assert.IsNotNull(ok);
        var drafts = ok.Value as IEnumerable<BrouillonBienResumeDto>;
        Assert.IsNotNull(drafts);
        Assert.AreEqual(12, drafts.Single().Id);
        Assert.AreEqual("identity-user-42", service.ReceivedIdentityUserId);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("geodata.wallonie.be/id/Address/123/1")]
    public async Task GetDraftShouldPreserveNullableValuesAndBestAddress(string? identifiantBest)
    {
        var service = new StubBienService(new Bien())
        {
            DraftResult = id => new BrouillonBienDetail { Id = id, IdentifiantAdresseBest = identifiantBest }
        };
        var controller = ControllerWithIdentity(service, "identity-user-42");

        IActionResult action = await controller.GetDraftAsync(
            12,
            CancellationToken.None);

        var ok = action as OkObjectResult;
        Assert.IsNotNull(ok);
        var draft = ok.Value as BrouillonBienDetailResponseDto;
        Assert.IsNotNull(draft);
        Assert.AreEqual(12, draft.Id);
        Assert.IsNull(draft.Titre);
        Assert.IsNull(draft.Prix);
        Assert.AreEqual(identifiantBest, draft.IdentifiantAdresseBest);
    }

    [TestMethod]
    [DataRow(true, true, false)]
    [DataRow(false, true, false)]
    [DataRow(true, false, false)]
    [DataRow(true, true, true)]
    public async Task VerifieLaCouvertureAvecLAdresseEnregistree(
        bool couvertureDetectee, bool enregistrementValide, bool coordonneesEnregistrees)
    {
        var service = new StubBienService(new Bien())
        {
            DraftResult = id => BrouillonPourLaCouverture(id, coordonneesEnregistrees)
        };
        var controller = ControllerWithIdentity(service, "identity-user-42");
        int appelsGeocodeur = 0;
        using var geocodage = new HttpClient(new CoverageHttpHandler(requete =>
        {
            appelsGeocodeur++;
            var adresse = QueryHelpers.ParseQuery(requete.Query);
            Assert.AreEqual("Rue du Trou du Sart", adresse["streetName"].ToString());
            Assert.AreEqual("10", adresse["houseNumber"].ToString());
            Assert.AreEqual("5380", adresse["postCode"].ToString());
            Assert.AreEqual("2A", adresse["boxNumber"].ToString());
            return JsonResponse("""
                {"items":[{"status":"current","houseNumber":"10","boxNumber":"2A",
                    "hasPostalInfo":{"postCode":"5380"},
                    "addressPosition":{"wgs84":{"lat":50.5367437,"long":4.9691449}}}]}
                """);
        })) { BaseAddress = new Uri("https://geocodeur.example/") };
        using var ibpt = new HttpClient(new CoverageHttpHandler(requete =>
        {
            Assert.AreEqual(coordonneesEnregistrees ? 0 : 1, appelsGeocodeur);
            var wms = QueryHelpers.ParseQuery(requete.Query);
            return couvertureDetectee && wms["LAYERS"] == "dp_landline_details:Proximus"
                ? JsonResponse("""
                    {"type":"FeatureCollection","features":[{
                        "geometry":{"type":"Point","coordinates":[4.96913633,50.53673833]},
                        "properties":{"Network":"FTTH/B","Technology":"XGSPON",
                            "Download":"8500 - 10000 Mbps","Upload":"5000 - 8500 Mbps"}}]}
                    """)
                : JsonResponse("""{"type":"FeatureCollection","features":[]}""");
        })) { BaseAddress = new Uri("https://ibpt.example/") };

        var sauvegarde = new StubCouvertureInternetRepository(enregistrementValide);
        IActionResult resultat = await controller.VerifierCouvertureInternetAsync(
            12, new VerificationCouvertureInternet(new BestAddressGeocoder(geocodage), new IbptFixedInternetClient(ibpt)),
            sauvegarde, CancellationToken.None);

        Assert.AreEqual("identity-user-42", service.ReceivedIdentityUserId);
        Assert.AreEqual(12, service.ReceivedId);
        Assert.AreEqual(coordonneesEnregistrees ? 0 : 1, appelsGeocodeur);
        Assert.HasCount(couvertureDetectee ? 1 : 0, sauvegarde.Couverture!);
        if (!enregistrementValide)
        {
            Assert.IsInstanceOfType<ConflictObjectResult>(resultat);
            return;
        }

        var ok = (OkObjectResult)resultat;
        var reponse = (CouvertureInternetBrouillonResponseDto)ok.Value!;
        if (couvertureDetectee)
        {
            Assert.AreEqual(new ReseauInternetResponseDto(
                "Proximus", "FTTH/B", "XGSPON", "8500 - 10000 Mbps", "5000 - 8500 Mbps"), reponse.Reseaux.Single());
        }
        else
        {
            Assert.IsEmpty(reponse.Reseaux);
        }
    }

    [TestMethod]
    [DataRow(null, false, StatusCodes.Status401Unauthorized)]
    [DataRow("autre-utilisateur", false, StatusCodes.Status404NotFound)]
    [DataRow("identity-user-42", true, StatusCodes.Status404NotFound)]
    public async Task NInterrogePasLesServicesSansAccesAUnBrouillon(
        string? identity, bool publie, int statutAttendu)
    {
        var service = new StubBienService(new Bien())
        {
            DraftResult = id => publie ? new BrouillonBienDetail
            {
                Id = id,
                StatutPublication = StatutAnnonce.Publiee,
                Rue = "Rue du Trou du Sart",
                Numero = "10",
                CodePostal = "5380"
            } : null
        };
        var controller = ControllerWithIdentity(service, identity);
        using var http = new HttpClient(new CoverageHttpHandler(_ => throw new AssertFailedException()))
        {
            BaseAddress = new Uri("https://inutilise.example/")
        };

        var sauvegarde = new StubCouvertureInternetRepository(true);
        IActionResult resultat = await controller.VerifierCouvertureInternetAsync(
            12, new VerificationCouvertureInternet(new BestAddressGeocoder(http), new IbptFixedInternetClient(http)),
            sauvegarde, CancellationToken.None);

        Assert.AreEqual(statutAttendu, ((ObjectResult)resultat).StatusCode);
        Assert.AreEqual(identity, service.ReceivedIdentityUserId);
        Assert.IsNull(sauvegarde.Couverture);
    }

    [TestMethod]
    [DataRow(false, false, StatusCodes.Status422UnprocessableEntity)]
    [DataRow(true, false, StatusCodes.Status502BadGateway)]
    [DataRow(false, true, StatusCodes.Status502BadGateway)]
    public async Task NEnregistrePasLaCouvertureSiLaVerificationEchoue(
        bool panneGeocodeur, bool panneIbpt, int statutAttendu)
    {
        var service = new StubBienService(new Bien()) { DraftResult = id => BrouillonPourLaCouverture(id) };
        var controller = ControllerWithIdentity(service, "identity-user-42");
        using var geocodage = new HttpClient(new CoverageHttpHandler(_ => panneGeocodeur
            ? JsonResponse("{}", HttpStatusCode.ServiceUnavailable)
            : JsonResponse(panneIbpt ? """
                {"items":[{"status":"current","houseNumber":"10","boxNumber":"2A",
                    "hasPostalInfo":{"postCode":"5380"},
                    "addressPosition":{"wgs84":{"lat":50.5367437,"long":4.9691449}}}]}
                """ : """{"items":[]}"""))) { BaseAddress = new Uri("https://geocodeur.example/") };
        using var ibpt = new HttpClient(new CoverageHttpHandler(_ => panneIbpt
            ? JsonResponse("{}", HttpStatusCode.ServiceUnavailable)
            : throw new AssertFailedException()))
        {
            BaseAddress = new Uri("https://ibpt.example/")
        };

        var sauvegarde = new StubCouvertureInternetRepository(true);
        IActionResult resultat = await controller.VerifierCouvertureInternetAsync(
            12, new VerificationCouvertureInternet(new BestAddressGeocoder(geocodage), new IbptFixedInternetClient(ibpt)),
            sauvegarde, CancellationToken.None);

        Assert.AreEqual(statutAttendu, ((ObjectResult)resultat).StatusCode);
        Assert.IsNull(sauvegarde.Couverture);
    }

    private static BrouillonBienDetail BrouillonPourLaCouverture(int id, bool avecCoordonnees = false) => new()
    {
        Id = id,
        StatutPublication = StatutAnnonce.Brouillon,
        AdresseConfidentielle = true,
        Rue = "Rue du Trou du Sart",
        Numero = "10",
        CodePostal = "5380",
        Boite = "2A",
        AdresseLatitude = avecCoordonnees ? 50.5367437 : null,
        AdresseLongitude = avecCoordonnees ? 4.9691449 : null
    };

    private static HttpResponseMessage JsonResponse(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class CoverageHttpHandler(Func<Uri, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request.RequestUri!));
    }

    private sealed class StubCouvertureInternetRepository(bool valide) : IBienCouvertureInternetRepository
    {
        public IReadOnlyList<FixedInternetCoverage>? Couverture { get; private set; }

        public Task<bool> EnregistrerAsync(
            string identityUserId, BrouillonBienDetail brouillon, IReadOnlyList<FixedInternetCoverage> couverture,
            DateTimeOffset verifieLeUtc, CancellationToken cancellationToken)
        {
            Assert.AreEqual("identity-user-42", identityUserId);
            Assert.AreEqual(12, brouillon.Id);
            Couverture = couverture;
            return Task.FromResult(valide);
        }
    }

    [TestMethod]
    public async Task TransmetLeDebitInternetMinimalALaRecherche()
    {
        var service = new StubBienService(new Bien());
        var controller = new BienController(service);

        var resultat = await controller.SearchAsync(
            new RechercheBiensQueryDto { DebitInternetMinMbps = 120.5m }, CancellationToken.None);

        Assert.IsInstanceOfType<OkObjectResult>(resultat.Result);
        Assert.AreEqual(120.5m, service.ReceivedSearchCriteria?.DebitInternetMinMbps);
    }

    [TestMethod]
    [DataRow(null, true)]
    [DataRow(0, true)]
    [DataRow(100, true)]
    [DataRow(-1, false)]
    public void ValideLeDebitInternetMinimal(int? debit, bool estValide)
    {
        var requete = new RechercheBiensQueryDto { DebitInternetMinMbps = debit };
        Assert.AreEqual(estValide, Validator.TryValidateObject(
            requete, new ValidationContext(requete), null, validateAllProperties: true));
    }

    [TestMethod]
    public async Task UpdateDraftShouldReturnNoContent()
    {
        var service = new StubBienService(new Bien());
        var controller = ControllerWithIdentity(service, "identity-user-42");
        using var provider = new ServiceCollection().BuildServiceProvider();
        using var verification = new VerificationCouvertureApresPublication(
            provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<VerificationCouvertureApresPublication>.Instance);

        IActionResult action = await controller.UpdateDraftAsync(
            12,
            new ModificationBrouillonBienRequestDto
            {
                TypeBienId = 1,
                TypeTransactionId = 1,
                Titre = "Maison familiale"
            },
            verification,
            CancellationToken.None);

        Assert.IsInstanceOfType<NoContentResult>(action);
        Assert.AreEqual(12, service.ReceivedId);
        Assert.AreEqual("identity-user-42", service.ReceivedIdentityUserId);
    }

    [TestMethod]
    public void ModificationRequestDtoCannotCarryOrOverwriteOwnerFields()
    {
        var dtoProperties = typeof(ModificationBrouillonBienRequestDto)
            .GetProperties()
            .Select(p => p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.IsFalse(dtoProperties.Contains("AnnonceurId"));
        Assert.IsFalse(dtoProperties.Contains("OwnerId"));
        Assert.IsFalse(dtoProperties.Contains("UtilisateurId"));
        Assert.IsFalse(dtoProperties.Contains("IdentityUserId"));
        Assert.IsFalse(dtoProperties.Contains("AgentId"));
    }

    [TestMethod]
    public async Task DeleteDraftShouldReturnNoContent()
    {
        var service = new StubBienService(new Bien());
        var controller = ControllerWithIdentity(service, "identity-user-42");

        IActionResult action = await controller.DeleteDraftAsync(
            12,
            CancellationToken.None);

        Assert.IsInstanceOfType<NoContentResult>(action);
        Assert.AreEqual(12, service.ReceivedId);
        Assert.AreEqual("identity-user-42", service.ReceivedIdentityUserId);
    }

    [TestMethod]
    public async Task ActionsOnColleagueListingShouldReturnForbiddenWithStableCode()
    {
        var service = new StubBienService(new Bien())
        {
            UpdateResult = StatutModificationBrouillonBien.Interdit,
            DeleteThrowsForbidden = true,
            PublishResult = new ResultatPublicationAnnonce(StatutPublicationAnnonce.Interdit),
            WithdrawResult = StatutRetraitAnnonce.Interdit,
        };
        var controller = ControllerWithIdentity(service, "identity-simple-agent");
        using var provider = new ServiceCollection().BuildServiceProvider();
        using var verification = new VerificationCouvertureApresPublication(
            provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<VerificationCouvertureApresPublication>.Instance);

        var update = await controller.UpdateDraftAsync(
            12,
            new ModificationBrouillonBienRequestDto { TypeBienId = 1, TypeTransactionId = 1 },
            verification,
            CancellationToken.None);
        var delete = await controller.DeleteDraftAsync(12, CancellationToken.None);
        var publish = await controller.PublishAsync(12, verification, CancellationToken.None);
        var withdraw = await controller.WithdrawAsync(12, CancellationToken.None);

        foreach (var action in new[] { update, delete, publish, withdraw })
        {
            var forbidden = action as ObjectResult;
            Assert.IsNotNull(forbidden);
            Assert.AreEqual(StatusCodes.Status403Forbidden, forbidden.StatusCode);
            string json = System.Text.Json.JsonSerializer.Serialize(forbidden.Value);
            StringAssert.Contains(json, $"\"code\":\"{ApiErrorCodes.PropertyNotOwned}\"");
        }
    }

    [TestMethod]
    public async Task DraftCompletenessShouldReturnComputedResult()
    {
        var service = new StubBienService(new Bien());
        var controller = ControllerWithIdentity(service, "identity-user-42");

        IActionResult action = await controller.GetDraftCompletenessAsync(
            12,
            CancellationToken.None);

        var ok = action as OkObjectResult;
        Assert.IsNotNull(ok);
        var response = ok.Value as CompletudeBrouillonResponseDto;
        Assert.IsNotNull(response);
        Assert.IsFalse(response.EstComplet);
        CollectionAssert.Contains(
            response.ChampsManquants.ToList(),
            ChampsCompletudeBrouillon.Photos);
    }

    [TestMethod]
    public async Task PublishedBienShouldReturnOkWithMappedDetail()
    {
        var expectedBien = BienForResponse();
        var service = new StubBienService(expectedBien);
        var controller = new BienController(service);
        using var cancellation = new CancellationTokenSource();

        ActionResult<BienDetailResponseDto> action =
            await controller.GetPublishedBienByIdAsync(
                42,
                cancellation.Token);

        var ok = action.Result as OkObjectResult;
        Assert.IsNotNull(ok);
        var response = ok.Value as BienDetailResponseDto;
        Assert.IsNotNull(response);
        Assert.AreEqual(42, response.Id);
        Assert.AreEqual("Maison familiale", response.Titre);
        Assert.AreEqual(1, service.PublishedCallCount);
        Assert.AreEqual(0, service.UnrestrictedCallCount);
        Assert.AreEqual(42, service.ReceivedId);
        Assert.AreEqual(cancellation.Token, service.ReceivedToken);
    }

    [TestMethod]
    public async Task MissingPublishedBienShouldReturnNotFound()
    {
        const string message = "Le bien avec l'ID 404 n'existe pas.";
        var service = new StubBienService(
            new KeyNotFoundException(message));
        var controller = new BienController(service);

        ActionResult<BienDetailResponseDto> action =
            await controller.GetPublishedBienByIdAsync(
                404,
                CancellationToken.None);

        var notFound = action.Result as NotFoundObjectResult;
        Assert.IsNotNull(notFound);
        Assert.IsNotNull(notFound.Value);
        object? returnedMessage = notFound.Value.GetType()
            .GetProperty("message")?
            .GetValue(notFound.Value);
        Assert.AreEqual(message, returnedMessage);
        Assert.AreEqual(1, service.PublishedCallCount);
        Assert.AreEqual(0, service.UnrestrictedCallCount);
    }

    private static Bien BienForResponse()
    {
        return new Bien
        {
            Id = 42,
            Titre = "Maison familiale",
            Rue = "Rue Saint-Gilles",
            CodePostal = 4000,
            Localite = "Liège",
            Province = "Liège",
            InformationAnnexes = []
        };
    }

    private static BienController ControllerWithIdentity(
        IBienService service,
        string? identityUserId)
    {
        var controller = new BienController(service);
        Claim[] claims = identityUserId is null
            ? []
            : [new Claim(JwtRegisteredClaimNames.Sub, identityUserId)];

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(
                    new ClaimsIdentity(claims, "Test"))
            }
        };

        return controller;
    }

    private sealed class StubBienService : IBienService
    {
        private readonly Bien? _bien;
        private readonly Exception? _publishedException;

        private readonly ResultatCreationBrouillonBien _draftResult;

        public StubBienService(Bien bien)
        {
            _bien = bien;
            _draftResult = new ResultatCreationBrouillonBien(
                StatutCreationBrouillonBien.Cree,
                101);
        }

        public StubBienService(
            Bien bien,
            ResultatCreationBrouillonBien draftResult)
        {
            _bien = bien;
            _draftResult = draftResult;
        }

        public StubBienService(Exception publishedException)
        {
            _publishedException = publishedException;
            _draftResult = new ResultatCreationBrouillonBien(
                StatutCreationBrouillonBien.Cree,
                101);
        }

        public int UnrestrictedCallCount { get; private set; }

        public int PublishedCallCount { get; private set; }

        public int CreateDraftCallCount { get; private set; }

        public string? ReceivedIdentityUserId { get; private set; }

        public int ReceivedTypeBienId { get; private set; }

        public int ReceivedTypeTransactionId { get; private set; }

        public int ReceivedId { get; private set; }

        public CancellationToken ReceivedToken { get; private set; }
        public IReadOnlyList<BienRechercheResume> Favorites { get; init; } = [];
        public Exception? FavoritesException { get; init; }
        public CriteresRechercheBiens? ReceivedSearchCriteria { get; private set; }
        public Func<int, BrouillonBienDetail?> DraftResult { get; init; } = id => new BrouillonBienDetail
        {
            Id = id,
            TypeBienId = 1,
            TypeTransactionId = 1
        };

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
            return Task.FromResult(_draftResult);
        }

        public Task<IReadOnlyList<BrouillonBienResume>> GetMyDraftsAsync(
            string identityUserId,
            CancellationToken cancellationToken)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedToken = cancellationToken;
            return Task.FromResult<IReadOnlyList<BrouillonBienResume>>(
            [
                new BrouillonBienResume
                {
                    Id = 12,
                    TypeBienId = 1,
                    TypeBien = "Maison",
                    TypeTransactionId = 1,
                    TypeTransaction = "Vente"
                }
            ]);
        }

        public Task<BrouillonBienDetail?> GetDraftAsync(
            string identityUserId,
            int bienId,
            CancellationToken cancellationToken)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            return Task.FromResult(DraftResult(bienId));
        }

        public StatutModificationBrouillonBien UpdateResult { get; set; } =
            StatutModificationBrouillonBien.Modifie;

        public bool DeleteThrowsForbidden { get; set; }

        public Task<StatutModificationBrouillonBien> UpdateDraftAsync(
            string identityUserId,
            int bienId,
            ModificationBrouillonBien modification,
            CancellationToken cancellationToken)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            return Task.FromResult(UpdateResult);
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
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            if (DeleteThrowsForbidden)
            {
                return Task.FromException<bool>(new BienNonPossedeException());
            }

            return Task.FromResult(true);
        }

        public Task<ResultatCompletudeBrouillon?>
            GetDraftCompletenessAsync(
                string identityUserId,
                int bienId,
                CancellationToken cancellationToken)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            return Task.FromResult<ResultatCompletudeBrouillon?>(
                new ResultatCompletudeBrouillon(
                [
                    ChampsCompletudeBrouillon.Photos
                ]));
        }

        public Task<ResultatPublicationAnnonce> PublishAsync(
            string identityUserId,
            int bienId,
            CancellationToken cancellationToken)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            return Task.FromResult(PublishResult);
        }

        public ResultatPublicationAnnonce PublishResult { get; set; } =
            new(StatutPublicationAnnonce.Publiee);

        public StatutRetraitAnnonce WithdrawResult { get; set; } =
            StatutRetraitAnnonce.Retiree;

        public Task<StatutRetraitAnnonce> WithdrawAsync(
            string identityUserId,
            int bienId,
            CancellationToken cancellationToken)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            return Task.FromResult(WithdrawResult);
        }

        public Task<Bien> GetBienByIdAsync(
            int id,
            CancellationToken cancellationToken)
        {
            UnrestrictedCallCount++;
            ReceivedId = id;
            ReceivedToken = cancellationToken;
            return Task.FromResult(_bien!);
        }

        public Task<Bien> GetPublishedBienByIdAsync(
            int id,
            CancellationToken cancellationToken)
        {
            PublishedCallCount++;
            ReceivedId = id;
            ReceivedToken = cancellationToken;

            if (_publishedException is not null)
            {
                return Task.FromException<Bien>(_publishedException);
            }

            return Task.FromResult(_bien!);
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
            return FavoritesException is null
                ? Task.FromResult(Favorites)
                : Task.FromException<IReadOnlyList<BienRechercheResume>>(FavoritesException);
        }

        public Task<IReadOnlyList<BienRechercheResume>> GetSimilarAsync(int id, CancellationToken cancellationToken, bool sameTransactionOnly = false, int? page = null) =>
            Task.FromResult<IReadOnlyList<BienRechercheResume>>([]);

        public Task<ResultatRechercheBiens> SearchAsync(CriteresRechercheBiens criteres, CancellationToken cancellationToken)
        {
            ReceivedSearchCriteria = criteres;
            return Task.FromResult(new ResultatRechercheBiens());
        }
    }
}
