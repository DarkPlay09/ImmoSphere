using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Abonnement;
using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Abonnement Premium du propriétaire particulier (A5) et statut des fonctionnalités Premium pour tout compte connecté (A4).
/// </summary>
[ApiController]
[Route("api/abonnement")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class AbonnementPersonnelController : ControllerBase
{
    private readonly IAbonnementPersonnelService _service;
    private readonly IVerificationAccesPremiumService _accesPremiumService;

    public AbonnementPersonnelController(
        IAbonnementPersonnelService service,
        IVerificationAccesPremiumService accesPremiumService)
    {
        _service = service;
        _accesPremiumService = accesPremiumService;
    }

    /// <summary>Statut des fonctionnalités (Premium, retouche photo IA, visites 360°) pour tout utilisateur connecté.</summary>
    [HttpGet("statut")]
    [ProducesResponseType<StatutAbonnementCompteResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetStatut(CancellationToken cancellationToken)
    {
        string? identityUserId = GetIdentityUserId();
        if (identityUserId is null)
        {
            return Unauthorized(new ApiError(ApiErrorCodes.AuthenticationRequired, "Session invalide."));
        }

        var statut = await _accesPremiumService.GetStatutCompteAsync(identityUserId, cancellationToken);
        return Ok(AbonnementPersonnelDtoMapper.ToDto(statut));
    }

    [HttpGet]
    [ProducesResponseType<AbonnementPersonnelResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetAbonnement(CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var abonnement = await _service.GetAbonnementAsync(identityUserId, cancellationToken);
            return Ok(AbonnementPersonnelDtoMapper.ToDto(abonnement));
        });

    [HttpGet("formules")]
    [ProducesResponseType<CatalogueFormulesResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetFormules(CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var formules = await _service.GetFormulesAsync(identityUserId, cancellationToken);
            return Ok(new CatalogueFormulesResponseDto(
                AbonnementAgenceDtoMapper.ToDtos(formules),
                _service.SimulationDeRefusDisponible));
        });

    [HttpPost("souscription")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ApiError>(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status402PaymentRequired)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Souscrire(SouscriptionAbonnementRequestDto request, CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var abonnement = await _service.SouscrireAsync(
                identityUserId,
                request.PlanId,
                SouscriptionAbonnementDtoMapper.ToSimulation(request.SimulateDecline),
                cancellationToken);
            return Ok(AbonnementPersonnelDtoMapper.ToDto(abonnement));
        });

    [HttpPost("renouvellement")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ApiError>(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status402PaymentRequired)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Renouveler(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RenouvellementAbonnementRequestDto? request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var abonnement = await _service.RenouvelerAsync(
                identityUserId,
                SouscriptionAbonnementDtoMapper.ToSimulation(request?.SimulateDecline ?? false),
                cancellationToken);
            return Ok(AbonnementPersonnelDtoMapper.ToDto(abonnement));
        });

    [HttpPost("resiliation")]
    [ProducesResponseType<AbonnementPersonnelResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Resilier(CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var abonnement = await _service.ResilierAsync(identityUserId, cancellationToken);
            return Ok(AbonnementPersonnelDtoMapper.ToDto(abonnement));
        });

    private async Task<IActionResult> ExecuteAsync(Func<string, Task<IActionResult>> action)
    {
        string? identityUserId = GetIdentityUserId();
        if (identityUserId is null)
        {
            return Unauthorized(new ApiError(ApiErrorCodes.AuthenticationRequired, "Session invalide."));
        }

        try
        {
            return await action(identityUserId);
        }
        catch (AbonnementPersonnelReserveAuxParticuliersException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiError(ApiErrorCodes.PersonalSubscriptionOnly, ex.Message));
        }
        catch (CompteUtilisateurIntrouvableException ex)
        {
            return NotFound(new ApiError(ApiErrorCodes.AuthenticationRequired, ex.Message));
        }
        catch (PaiementEnAttenteException attente)
        {
            return Accepted(new { checkoutUrl = attente.Url.AbsoluteUri });
        }
        catch (CheckoutConcurrentException ex)
        {
            return Conflict(new ApiError("CHECKOUT_PENDING", ex.Message));
        }
        catch (CheckoutIndisponibleException ex)
        {
            return StatusCode(503, new ApiError("CHECKOUT_UNAVAILABLE", ex.Message));
        }
        catch (PaiementRefuseException ex)
        {
            return StatusCode(StatusCodes.Status402PaymentRequired, new ApiError(ApiErrorCodes.PaymentDeclined, ex.Message));
        }
        catch (FormuleIntrouvableException ex)
        {
            return NotFound(new ApiError(ApiErrorCodes.PlanNotFound, ex.Message));
        }
        catch (FormuleNonSouscriptibleException ex)
        {
            return Conflict(new ApiError(ApiErrorCodes.PlanNotSubscribable, ex.Message));
        }
        catch (AbonnementDejaActifException ex)
        {
            return Conflict(new ApiError(ApiErrorCodes.SubscriptionAlreadyActive, ex.Message));
        }
        catch (AbonnementDejaResilieException ex)
        {
            return Conflict(new ApiError(ApiErrorCodes.SubscriptionAlreadyCancelled, ex.Message));
        }
        catch (AucunAbonnementActifException ex)
        {
            return Conflict(new ApiError(ApiErrorCodes.NoActiveSubscription, ex.Message));
        }
        catch (SouscriptionModifieeException ex)
        {
            return Conflict(new ApiError(ApiErrorCodes.SubscriptionChanged, ex.Message));
        }
    }

    private string? GetIdentityUserId() =>
        User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value is { Length: > 0 } value ? value : null;
}
