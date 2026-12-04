using ImmoSphere.Api.Dtos.Notaries;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Exceptions.Notaries;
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
            var response = ToResponse(notaries);

            _logger.LogInformation("Notaires récupérés : {Count}", response.Count);
            return Ok(response);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Erreur serveur lors de la récupération des notaires");
            return Problem("Une erreur interne est survenue.");
        }
    }

    /**
     * Route : /api/notaries/search
     * Exemple : /api/notaries/search?name=Dubois&city=Liège&province=Liège
     * Les trois critères sont facultatifs et cumulables.
     * Retourne uniquement les notaires vérifiés correspondant aux critères.
     */
    [HttpGet("search")]
    public async Task<IActionResult> SearchNotariesAsync(
        [FromQuery] string? name = null,
        [FromQuery] string? city = null,
        [FromQuery] string? province = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Nouvelle requête : recherche de notaires");

            var notaries = await _service.SearchNotariesAsync(name, city, province, cancellationToken);
            var response = ToResponse(notaries);

            _logger.LogInformation("Recherche de notaires terminée : {Count} résultat(s)", response.Count);
            return Ok(response);
        }
        catch (RechercheTropLongueException e)
        {
            _logger.LogWarning(e, "Recherche de notaires refusée : critère trop long");
            return BadRequest(new { message = e.Message });
        }
        catch (InvalidNotarySearchException e)
        {
            _logger.LogWarning(e, "Recherche de notaires refusée : critère invalide");
            return BadRequest(new { message = e.Message });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Erreur inattendue lors de la recherche de notaires");
            return Problem("Une erreur interne est survenue.");
        }
    }

    private static List<NotaryResponseDto> ToResponse(IReadOnlyList<Notary> notaries)
    {
        return notaries.Select(n => new NotaryResponseDto(
            n.Id, n.FullName, n.Province, n.Languages, n.Email,
            n.Street, n.Number, n.Box, n.PostalCode, n.City, n.Description)).ToList();
    }

    [HttpGet("{id}")]
    public Task<IActionResult> GetNotaryByIdAsync(string id)
    {
        return new Task<IActionResult>(BadRequest);
    }
}