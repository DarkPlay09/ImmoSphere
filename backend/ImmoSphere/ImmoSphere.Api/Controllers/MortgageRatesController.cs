using System.Globalization;
using ImmoSphere.Api.Dtos.Financement;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/mortgage-rates")]
[AllowAnonymous]
public sealed class MortgageRatesController(
    IServiceTauxHypothecaireReference service)
    : ControllerBase
{
    /// <summary>
    /// Récupère le dernier taux hypothécaire de référence belge
    /// disponible auprès de la Banque centrale européenne.
    /// </summary>
    [HttpGet]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    [ProducesResponseType<MortgageRatesResponseDto>(
        StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(
        StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<MortgageRatesResponseDto>> Get(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultat = await service.ObtenirAsync(
                cancellationToken);

            var taux = resultat.Taux;

            var referenceRate = new MortgageReferenceRateDto(
                AnnualRatePercent: taux.TauxAnnuelPourcent,
                ReferenceMonth: taux.MoisReference.ToString(
                    "yyyy-MM",
                    CultureInfo.InvariantCulture),
                Source: taux.Source,
                SourceUrl: taux.UrlSource.AbsoluteUri,
                RetrievedAt: taux.RecupereLe,
                InitialFixationOverYears:
                    taux.FixationInitialeSuperieureAAnnees,
                RefreshUnavailable:
                    resultat.ActualisationIndisponible);

            return Ok(
                new MortgageRatesResponseDto(referenceRate));
        }
        catch (TauxHypothecaireIndisponibleException exception)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new ApiError(
                    ApiErrorCodes.MortgageRatesUnavailable,
                    exception.Message));
        }
    }
}