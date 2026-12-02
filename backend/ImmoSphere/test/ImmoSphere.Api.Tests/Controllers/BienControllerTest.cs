using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.Biens;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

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

        IActionResult action = await controller.PublishAsync(
            12,
            CancellationToken.None);

        var ok = action as OkObjectResult;
        Assert.IsNotNull(ok);
        Assert.AreEqual(12, service.ReceivedId);
        Assert.AreEqual("identity-user-42", service.ReceivedIdentityUserId);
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
    public async Task GetDraftShouldPreserveNullableValues()
    {
        var service = new StubBienService(new Bien());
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
    }

    [TestMethod]
    public async Task UpdateDraftShouldReturnNoContent()
    {
        var service = new StubBienService(new Bien());
        var controller = ControllerWithIdentity(service, "identity-user-42");

        IActionResult action = await controller.UpdateDraftAsync(
            12,
            new ModificationBrouillonBienRequestDto
            {
                TypeBienId = 1,
                TypeTransactionId = 1,
                Titre = "Maison familiale"
            },
            CancellationToken.None);

        Assert.IsInstanceOfType<NoContentResult>(action);
        Assert.AreEqual(12, service.ReceivedId);
        Assert.AreEqual("identity-user-42", service.ReceivedIdentityUserId);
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
            return Task.FromResult<BrouillonBienDetail?>(
                new BrouillonBienDetail
                {
                    Id = bienId,
                    TypeBienId = 1,
                    TypeTransactionId = 1
                });
        }

        public Task<StatutModificationBrouillonBien> UpdateDraftAsync(
            string identityUserId,
            int bienId,
            ModificationBrouillonBien modification,
            CancellationToken cancellationToken)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
            return Task.FromResult(
                StatutModificationBrouillonBien.Modifie);
        }

        public Task<bool> DeleteDraftAsync(
            string identityUserId,
            int bienId,
            CancellationToken cancellationToken)
        {
            ReceivedIdentityUserId = identityUserId;
            ReceivedId = bienId;
            ReceivedToken = cancellationToken;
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
            return Task.FromResult(
                new ResultatPublicationAnnonce(
                    StatutPublicationAnnonce.Publiee));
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

        public Task<ResultatRechercheBiens> SearchAsync(CriteresRechercheBiens criteres, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}
