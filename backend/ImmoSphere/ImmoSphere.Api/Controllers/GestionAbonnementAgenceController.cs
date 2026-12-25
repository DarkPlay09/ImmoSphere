using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Abonnement de l'agence de l'agent gestionnaire connecté (UC26, US 26.7 + UC24) : consultation,
/// catalogue des formules, résiliation, souscription et renouvellement avec paiement (simulé).
/// L'agence vient toujours du jeton, jamais de l'URL ni des paramètres.
/// </summary>
[Route("api/gestion/agence/abonnement")]
public class GestionAbonnementAgenceController : GestionAgenceControllerBase
{
    private readonly IAbonnementAgenceService _service;
    private readonly ISouscriptionAgenceService _souscriptionService;

    public GestionAbonnementAgenceController(
        IAbonnementAgenceService service,
        ISouscriptionAgenceService souscriptionService,
        ILogger<GestionAbonnementAgenceController> logger)
        : base(logger)
    {
        _service = service;
        _souscriptionService = souscriptionService;
    }

    [HttpGet]
    [ProducesResponseType<AbonnementAgenceResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetAbonnement(CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var abonnement = await _service.GetAbonnementAsync(identityUserId, cancellationToken);
            return Ok(AbonnementAgenceDtoMapper.ToDto(abonnement));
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
                _souscriptionService.SimulationDeRefusDisponible));
        });

    [HttpPost("resiliation")]
    [ProducesResponseType<AbonnementAgenceResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> ResilierAbonnement(CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            try
            {
                var abonnement = await _service.ResilierAbonnementAsync(identityUserId, cancellationToken);
                return Ok(AbonnementAgenceDtoMapper.ToDto(abonnement));
            }
            catch (AbonnementDejaResilieException ex)
            {
                return Conflict(new ApiError(ApiErrorCodes.SubscriptionAlreadyCancelled, ex.Message));
            }
            catch (AucunAbonnementActifException ex)
            {
                return Conflict(new ApiError(ApiErrorCodes.NoActiveSubscription, ex.Message));
            }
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
        ExecuteAsync(identityUserId => ExecuterPaiementAsync(
            identityUserId,
            () => _souscriptionService.SouscrireAsync(
                identityUserId,
                request.PlanId,
                SouscriptionAbonnementDtoMapper.ToSimulation(request.SimulateDecline),
                cancellationToken),
            cancellationToken));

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
        ExecuteAsync(identityUserId => ExecuterPaiementAsync(
            identityUserId,
            () => _souscriptionService.RenouvelerAsync(
                identityUserId,
                SouscriptionAbonnementDtoMapper.ToSimulation(request?.SimulateDecline ?? false),
                cancellationToken),
            cancellationToken));

    /// <summary>
    /// Exécute une opération payante puis renvoie l'abonnement tel que la page le consulte ;
    /// traduit les refus métier en codes stables (402 paiement refusé, 404 formule inconnue, 409 conflits).
    /// </summary>
    private async Task<IActionResult> ExecuterPaiementAsync(
        string identityUserId,
        Func<Task> operation,
        CancellationToken cancellationToken)
    {
        try
        {
            await operation();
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
        catch (AucunAbonnementActifException ex)
        {
            return Conflict(new ApiError(ApiErrorCodes.NoActiveSubscription, ex.Message));
        }
        catch (SouscriptionModifieeException ex)
        {
            return Conflict(new ApiError(ApiErrorCodes.SubscriptionChanged, ex.Message));
        }

        var abonnement = await _service.GetAbonnementAsync(identityUserId, cancellationToken);
        return Ok(AbonnementAgenceDtoMapper.ToDto(abonnement));
    }
}
