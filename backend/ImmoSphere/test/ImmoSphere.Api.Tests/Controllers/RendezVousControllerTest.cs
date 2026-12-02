using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;

using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.RendezVous;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class RendezVousControllerTest
{
    private StubRendezVousService _service = null!;
    private RendezVousController _controller = null!;

    [TestInitialize]
    public void Initialize()
    {
        _service = new StubRendezVousService();
        _controller = CreateController("user-1");
    }

    [TestMethod]
    public async Task ShouldReturnCreatedAppointment()
    {
        var result = await _controller.CreateAsync(
            new CreationRendezVousRequestDto
            {
                BienId = 5,
                DisponibiliteId = 8
            },
            CancellationToken.None);

        var response = result as ObjectResult;

        Assert.IsNotNull(response);
        Assert.AreEqual(201, response.StatusCode);

        var dto =
            response.Value as CreationRendezVousResponseDto;

        Assert.IsNotNull(dto);
        Assert.AreEqual(42, dto.Id);
        Assert.AreEqual(StatutsRendezVous.Propose, dto.Statut);

        Assert.AreEqual("user-1", _service.ReceivedIdentity);
        Assert.AreEqual(5, _service.ReceivedBienId);
        Assert.AreEqual(8, _service.ReceivedDisponibiliteId);
    }

    [TestMethod]
    [DataRow(StatutCreationRendezVous.BienIntrouvable,
        404, "property_not_found")]
    [DataRow(StatutCreationRendezVous.CreneauIntrouvable,
        404, "slot_not_found")]
    [DataRow(StatutCreationRendezVous.CreneauIndisponible,
        409, "slot_unavailable")]
    [DataRow(StatutCreationRendezVous.DemandeurIntrouvable,
        403, "user_profile_not_found")]
    [DataRow(StatutCreationRendezVous.AnnonceurIndisponible,
        409, "advertiser_unavailable")]
    [DataRow(StatutCreationRendezVous.PropreBien,
        403, "own_property")]
    public async Task ShouldMapCreationErrors(
        StatutCreationRendezVous statut,
        int expectedStatus,
        string expectedCode)
    {
        _service.CreationResult = new(statut);

        var result = await _controller.CreateAsync(
            new CreationRendezVousRequestDto
            {
                BienId = 5,
                DisponibiliteId = 8
            },
            CancellationToken.None);

        AssertError(result, expectedStatus, expectedCode);
    }

    [TestMethod]
    public async Task MissingIdentityShouldReturnUnauthorized()
    {
        var controller = CreateController(null);

        var result = await controller.GetMesDemandesAsync(
            CancellationToken.None);

        AssertError(
            result,
            401,
            "authentication_required");

        Assert.IsNull(_service.ReceivedIdentity);
    }

    [TestMethod]
    public async Task ShouldReturnCurrentUserAppointments()
    {
        var result = await _controller.GetMesDemandesAsync(
            CancellationToken.None);

        var response = result as OkObjectResult;

        Assert.IsNotNull(response);

        var appointments =
            response.Value as List<RendezVousResponseDto>;

        Assert.IsNotNull(appointments);
        Assert.AreEqual(1, appointments.Count);
        Assert.AreEqual(42, appointments[0].Id);
        Assert.AreEqual("user-1", _service.ReceivedIdentity);
    }

    [TestMethod]
    public async Task AcceptanceShouldReturnNoContent()
    {
        var result = await _controller.AccepterAsync(
            42,
            CancellationToken.None);

        Assert.IsInstanceOfType<NoContentResult>(result);

        Assert.AreEqual(42, _service.ReceivedRendezVousId);
        Assert.AreEqual("accept", _service.ReceivedAction);
    }

    [TestMethod]
    public async Task RefusalShouldReturnNoContent()
    {
        var result = await _controller.RefuserAsync(
            42,
            CancellationToken.None);

        Assert.IsInstanceOfType<NoContentResult>(result);
        Assert.AreEqual("refuse", _service.ReceivedAction);
    }

    [TestMethod]
    [DataRow(StatutTraitementRendezVous.Introuvable,
        404, "appointment_not_found")]
    [DataRow(StatutTraitementRendezVous.Interdit,
        403, "access_denied")]
    [DataRow(StatutTraitementRendezVous.DemandeurIntrouvable,
        403, "user_profile_not_found")]
    [DataRow(StatutTraitementRendezVous.EtatInvalide,
        409, "invalid_appointment_state")]
    [DataRow(StatutTraitementRendezVous.CreneauIndisponible,
        409, "slot_unavailable")]
    public async Task ShouldMapTreatmentErrors(
        StatutTraitementRendezVous statut,
        int expectedStatus,
        string expectedCode)
    {
        _service.TraitementResult = statut;

        var result = await _controller.AccepterAsync(
            42,
            CancellationToken.None);

        AssertError(result, expectedStatus, expectedCode);
    }

    [TestMethod]
    public async Task ShouldReturnAvailableSlots()
    {
        var controller = new DisponibilitesController(_service);

        var result = await controller.GetAsync(
            5,
            CancellationToken.None);

        var response = result.Result as OkObjectResult;

        Assert.IsNotNull(response);

        var slots =
            response.Value as List<CreneauVisiteResponseDto>;

        Assert.IsNotNull(slots);
        Assert.AreEqual(1, slots.Count);
        Assert.AreEqual(8, slots[0].Id);
        Assert.AreEqual(45, slots[0].DureeMinutes);
    }

    [TestMethod]
    public async Task UnknownPropertyShouldReturnNotFound()
    {
        _service.PropertyExists = false;

        var controller = new DisponibilitesController(_service);

        var result = await controller.GetAsync(
            404,
            CancellationToken.None);

        Assert.IsNotNull(result.Result);

        AssertError(
            result.Result,
            404,
            "property_not_found");
    }

    private RendezVousController CreateController(
        string? identityUserId)
    {
        var identity = identityUserId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                [
                    new Claim(
                        JwtRegisteredClaimNames.Sub,
                        identityUserId)
                ],
                "Bearer");

        return new RendezVousController(_service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            }
        };
    }

    private static void AssertError(
        IActionResult result,
        int expectedStatus,
        string expectedCode)
    {
        var response = result as ObjectResult;

        Assert.IsNotNull(response);
        Assert.AreEqual(expectedStatus, response.StatusCode);

        var json = JsonSerializer.SerializeToElement(
            response.Value);

        Assert.AreEqual(
            expectedCode,
            json.GetProperty("code").GetString());
    }

    private sealed class StubRendezVousService :
        IRendezVousService
    {
        public Task<ResultatPropositionModification> ProposerModificationAsync(
            string identityUserId,
            int rendezVousId,
            int nouvelleDisponibiliteId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ConsultationModificationsRendezVous> ConsulterModificationsAsync(
            string identityUserId,
            int rendezVousId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<StatutTraitementModification> TraiterModificationAsync(
            string identityUserId,
            int rendezVousId,
            int modificationId,
            bool accepter,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<StatutAnnulationRendezVous> AnnulerAsync(
            string identityUserId,
            int rendezVousId,
            string? motif,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public string? ReceivedIdentity { get; private set; }

        public int ReceivedBienId { get; private set; }

        public int ReceivedDisponibiliteId { get; private set; }

        public int ReceivedRendezVousId { get; private set; }

        public string? ReceivedAction { get; private set; }

        public bool PropertyExists { get; set; } = true;

        public ResultatCreationRendezVous CreationResult
            { get; set; } = new(
                StatutCreationRendezVous.Cree, 42);

        public StatutTraitementRendezVous TraitementResult
            { get; set; } =
                StatutTraitementRendezVous.Traite;

        public Task<IReadOnlyList<CreneauVisite>>
            GetDisponibilitesAsync(
                int bienId,
                CancellationToken cancellationToken = default)
        {
            if (!PropertyExists)
            {
                throw new KeyNotFoundException();
            }

            return Task.FromResult<IReadOnlyList<CreneauVisite>>(
            [
                new CreneauVisite(
                    8,
                    new DateOnly(2026, 12, 4),
                    new TimeOnly(14, 0),
                    45)
            ]);
        }

        public Task<ResultatCreationRendezVous> CreateAsync(
            string identityUserId,
            int bienId,
            int disponibiliteId,
            CancellationToken cancellationToken = default)
        {
            ReceivedIdentity = identityUserId;
            ReceivedBienId = bienId;
            ReceivedDisponibiliteId = disponibiliteId;

            return Task.FromResult(CreationResult);
        }

        public Task<IReadOnlyList<RendezVousResume>>
            GetMesDemandesAsync(
                string identityUserId,
                CancellationToken cancellationToken = default)
        {
            ReceivedIdentity = identityUserId;

            return Task.FromResult<IReadOnlyList<RendezVousResume>>(
            [
                new RendezVousResume(
                    42,
                    5,
                    "Maison de test",
                    8,
                    new DateTime(
                        2026, 12, 4, 13, 0, 0,
                        DateTimeKind.Utc),
                    45,
                    StatutsRendezVous.Propose,
                    "Emma",
                    "Dubois")
            ]);
        }

        public Task<IReadOnlyList<RendezVousResume>>
            GetDemandesRecuesAsync(
                string identityUserId,
                CancellationToken cancellationToken = default)
        {
            return GetMesDemandesAsync(
                identityUserId,
                cancellationToken);
        }

        public Task<StatutTraitementRendezVous> AccepterAsync(
            string identityUserId,
            int rendezVousId,
            CancellationToken cancellationToken = default)
        {
            ReceivedIdentity = identityUserId;
            ReceivedRendezVousId = rendezVousId;
            ReceivedAction = "accept";

            return Task.FromResult(TraitementResult);
        }

        public Task<StatutTraitementRendezVous> RefuserAsync(
            string identityUserId,
            int rendezVousId,
            CancellationToken cancellationToken = default)
        {
            ReceivedIdentity = identityUserId;
            ReceivedRendezVousId = rendezVousId;
            ReceivedAction = "refuse";

            return Task.FromResult(TraitementResult);
        }
    }
}