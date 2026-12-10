using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Conditions d'utilisation publiques (pied de page, UC 36) : dernière version publiée dans la langue
/// demandée (<c>?lang=</c> ou en-tête <c>Accept-Language</c>), avec repli sur le français. Le brouillon n'est jamais exposé.
/// </summary>
[ApiController]
[Route("api/conditions-utilisation")]
[AllowAnonymous]
public sealed class ConditionsUtilisationController : ControllerBase
{
    private readonly IConditionsUtilisationService _service;

    public ConditionsUtilisationController(IConditionsUtilisationService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType<ConditionsPublieesResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get([FromQuery] string? lang = null, CancellationToken cancellationToken = default)
    {
        string? langue = string.IsNullOrWhiteSpace(lang) ? Request?.Headers.AcceptLanguage.ToString() : lang;
        var conditions = await _service.GetPublieesAsync(langue, cancellationToken);

        return conditions is null
            ? NotFound(new ApiError(ApiErrorCodes.TermsNotPublished, "Aucune version publiée."))
            : Ok(new ConditionsPublieesResponseDto(conditions.Langue, conditions.Contenu, conditions.DatePublicationUtc));
    }
}
