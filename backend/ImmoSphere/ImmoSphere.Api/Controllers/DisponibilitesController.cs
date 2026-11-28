using ImmoSphere.Api.Dtos.RendezVous;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/biens/{bienId:int}/disponibilites")]
public sealed class DisponibilitesController : ControllerBase
{
    private readonly IRendezVousService _service;

    public DisponibilitesController(
        IRendezVousService service)
    {
        _service = service;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<
        IReadOnlyList<CreneauVisiteResponseDto>>> GetAsync(
        int bienId,
        CancellationToken cancellationToken)
    {
        try
        {
            var disponibilites =
                await _service.GetDisponibilitesAsync(
                    bienId,
                    cancellationToken);

            var response = disponibilites
                .Select(creneau =>
                    new CreneauVisiteResponseDto(
                        creneau.Id,
                        creneau.Date,
                        creneau.Heure,
                        creneau.DureeMinutes))
                .ToList();

            return Ok(response);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(new
            {
                code = "invalid_property_id",
                message = exception.Message
            });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new
            {
                code = "property_not_found",
                message = exception.Message
            });
        }
    }
}