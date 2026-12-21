using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Api.Dtos.Notaries;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Exceptions.Notaries;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Notaries;

[ApiController]
[Route("api/notaries")]
public class NotaryController : ControllerBase
{
    private readonly INotariesService _service;
    private readonly ILogger<NotaryController> _logger;
    private readonly ISignalementAvisService? _signalementService;

    public NotaryController(
        INotariesService service,
        ILogger<NotaryController> logger,
        ISignalementAvisService? signalementService = null)
    {
        _service = service;
        _logger = logger;
        _signalementService = signalementService;
    }

    /**
     * Route : /api/notaries
     * Retourne tous les notaires vérifiés.
     * Chaque notaire contient son identifiant, son nom complet,
     * sa province, sa / ses langue(s), son adresse e-mail,
     * l’adresse de son étude notariale et sa description.
     */
    [HttpGet("")]
    public async Task<IActionResult> GetAllNotariesAsync()
    {
        try
        {
            _logger.LogInformation("Nouvelle requête : récupération des notaires");
            var notaries = await _service.GetAllNotariesAsync();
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
        [FromQuery] string? province = null)
    {
        try
        {
            _logger.LogInformation("Nouvelle requête : recherche de notaires");

            var notaries = await _service.SearchNotariesAsync(name, city, province);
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
        catch (Exception e)
        {
            _logger.LogError(e, "Erreur inattendue lors de la recherche de notaires");
            return Problem("Une erreur interne est survenue.");
        }
    }

    /**
     * Route : /api/notaries/{id}
     * Retourne le profil d'un notaire vérifié à partir de son identifiant Identity.
     * Retourne 404 si le notaire n'existe pas ou n'est pas visible dans l'annuaire.
     */
    [HttpGet("{id}")]
    public async Task<IActionResult> GetNotaryByIdAsync(string id)
    {
        try
        {
            _logger.LogInformation("Nouvelle requête : récupération du notaire {Id}", id);
            var notary = await _service.GetNotaryByIdAsync(id);

            if (notary is null)
            {
                _logger.LogInformation("Notaire introuvable : {Id}", id);
                return NotFound();
            }

            var avisSignales = _signalementService is null || notary.Reviews.Count == 0
                ? null
                : await _signalementService.GetAvisSignalesParUtilisateurAsync(
                    User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value,
                    notary.Reviews.Select(a => a.Id).ToArray());

            var summary = notary.GetReviewSummary();
            var response = ToResponse(notary) with
            {
                ReviewSummary = new NotaryReviewSummaryDto(
                    summary.NoteMoyenne,
                    summary.NombreAvis,
                    summary.Repartition.Select(niveau => new RatingCountDto
                    {
                        Rating = niveau.Note,
                        Count = niveau.Nombre
                    }).ToList()),
                Reviews = notary.Reviews
                    .Select(avis => AvisDtoMapper.ToDto(avis, avisSignales))
                    .ToList()
            };

            return Ok(response);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Erreur serveur lors de la récupération du notaire {Id}", id);
            return Problem("Une erreur interne est survenue.");
        }
    }

    private static List<NotaryResponseDto> ToResponse(IReadOnlyList<Notary> notaries)
    {
        return notaries.Select(ToResponse).ToList();
    }

    private static NotaryResponseDto ToResponse(Notary n)
    {
        return new NotaryResponseDto(
            n.Id, n.FullName, n.Province, n.Languages, n.Email,
            n.Street, n.Number, n.Box, n.PostalCode, n.City, n.Description,
            n.IsIdentityVerified, n.IsBceValidated, n.IsVerified,
            n.Phone, n.ImageUrl, n.BceNumber);
    }
}