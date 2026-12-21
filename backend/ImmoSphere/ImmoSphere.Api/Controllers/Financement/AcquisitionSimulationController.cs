using ImmoSphere.Api.Dtos.Financement;
using ImmoSphere.Domain.Core.Financement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Financement;

[ApiController]
[Route("api/acquisition-simulation")]
public sealed class AcquisitionSimulationController : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(
        typeof(AcquisitionSimulationResult),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public ActionResult<AcquisitionSimulationResult> Calculate(
        [FromQuery] AcquisitionSimulationRequestDto request)
    {
        if (
            request.PurchasePrice is not decimal purchasePrice ||
            request.EligibleForReducedRegime is not bool eligible ||
            request.ReferenceDate is not DateOnly referenceDate ||
            string.IsNullOrWhiteSpace(request.Region)
        )
        {
            return BadRequest(new
            {
                code = "missingParameters"
            });
        }

        var region = request.Region.Trim().ToLowerInvariant();

        if (!AcquisitionCalculator.IsValidPrice(purchasePrice))
        {
            return BadRequest(new
            {
                code = "invalidPurchasePrice"
            });
        }

        if (!AcquisitionCalculator.IsSupportedRegion(region))
        {
            return BadRequest(new
            {
                code = "invalidRegion"
            });
        }

        if (!AcquisitionCalculator.IsSupportedDate(referenceDate))
        {
            return UnprocessableEntity(new
            {
                code = "unsupportedReferenceDate"
            });
        }

        var result = AcquisitionCalculator.Calculate(
            purchasePrice,
            region,
            eligible,
            referenceDate);

        return Ok(result);
    }
}