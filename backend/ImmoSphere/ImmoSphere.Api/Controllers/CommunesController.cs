using ImmoSphere.Api.Dtos.Biens;
using ImmoSphere.Infrastructure.Connectivity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/communes")]
public sealed class CommunesController : ControllerBase
{
    [HttpGet("repere")]
    public ActionResult<PositionBienResponseDto> TrouverRepere(
        [FromQuery] string? localite, [FromQuery] string? codePostal)
    {
        var position = ReferentielCommunes.TrouverRepere(localite, codePostal);
        if (position is null)
            return NotFound();

        return new PositionBienResponseDto(position.Latitude, position.Longitude);
    }
}
