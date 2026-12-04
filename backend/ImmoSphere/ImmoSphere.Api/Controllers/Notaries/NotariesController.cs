using ImmoSphere.Api.Dtos.Notaries;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Notaries;

[ApiController]
[Route("api/notaries")]
public class NotariesController : ControllerBase
{
    private readonly INotariesService _service;
    private readonly ILogger<NotariesController> _logger;

    public NotariesController(INotariesService service, ILogger<NotariesController> logger)
    {
        _service = service;
        _logger = logger;
    }

    /**
     * Route : /api/notaries
     * Retourne tous les notaires vérifiés.
     * Chaque notaire contient son identifiant, son nom complet,
     * sa province, sa / ses langue(s), son adresse e-mail,
     * l’adresse de son étude notariale et sa description.
     */
    [HttpGet("")]
    public async Task<IActionResult> GetAllNotariesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Nouvelle requête : récupération des notaires");
            var notaries = await _service.GetAllNotariesAsync(cancellationToken);
            var response = notaries.Select(n => new NotaryResponseDto(
                n.Id, n.FullName, n.Province, n.Languages, n.Email,
                n.Street, n.Number, n.Box, n.PostalCode, n.City, n.Description)).ToList();

            _logger.LogInformation("Notaires récupérés : {Count}", response.Count);
            return Ok(response);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Erreur serveur lors de la récupération des notaires");
            return Problem("Une erreur interne est survenue.");
        }
    }

    [HttpGet("{id}")]
    public Task<IActionResult> GetNotaryByIdAsync(string id)
    {
        return new Task<IActionResult>(BadRequest);
    }
}