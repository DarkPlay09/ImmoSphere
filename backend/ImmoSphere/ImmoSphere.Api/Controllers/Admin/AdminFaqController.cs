using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Admin;

/// <summary>Administration de la FAQ en 4 langues (UC 38, US 38.1 à 38.3).</summary>
[Route("api/admin/faq")]
public sealed class AdminFaqController : AdminControllerBase
{
    private readonly IFaqAdminService _service;
    private readonly ILogger<AdminFaqController> _logger;

    public AdminFaqController(IFaqAdminService service, ILogger<AdminFaqController> logger)
        : base(logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType<PageFaqAdminResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> List(
        [FromQuery] string? recherche = null,
        [FromQuery] string? categorie = null,
        [FromQuery] int page = 1,
        [FromQuery] int taillePage = ReglesModerationAdmin.TaillePageParDefaut,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
            Ok(ContenusAdminDtoMapper.ToDto(
                await _service.ListAsync(identityUserId, recherche, categorie, page, taillePage, cancellationToken))));

    [HttpPost]
    [ProducesResponseType<QuestionFaqAdminDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    public Task<IActionResult> Create([FromBody] QuestionFaqAdminRequestDto? request, CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var question = await _service.CreerAsync(
                identityUserId, request?.Categorie, ContenusAdminDtoMapper.ToTextes(request?.Textes), cancellationToken);
            _logger.LogInformation("Question de FAQ {FaqId} créée.", question.Id);
            return StatusCode(StatusCodes.Status201Created, ContenusAdminDtoMapper.ToDto(question));
        });

    [HttpPut("{id:int}")]
    [ProducesResponseType<QuestionFaqAdminDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Update(
        int id,
        [FromBody] QuestionFaqAdminRequestDto? request,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var question = await _service.ModifierAsync(
                identityUserId, id, request?.Categorie, ContenusAdminDtoMapper.ToTextes(request?.Textes), cancellationToken);
            _logger.LogInformation("Question de FAQ {FaqId} modifiée.", id);
            return Ok(ContenusAdminDtoMapper.ToDto(question));
        });

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            await _service.SupprimerAsync(identityUserId, id, cancellationToken);
            _logger.LogInformation("Question de FAQ {FaqId} retirée.", id);
            return NoContent();
        });
}
