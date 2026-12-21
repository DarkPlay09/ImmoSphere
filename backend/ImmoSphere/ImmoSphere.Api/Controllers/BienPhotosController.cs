using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Biens;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/biens/{bienId:int}/brouillon/photos")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class BienPhotosController : ControllerBase
{
    private readonly IBienPhotoService _service;
    private readonly ConfigurationAnnonces _configuration;

    public BienPhotosController(
        IBienPhotoService service,
        ConfigurationAnnonces configuration)
    {
        _service = service;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> GetAsync(
        int bienId,
        CancellationToken cancellationToken)
    {
        string? identity = GetIdentity();
        if (identity is null) return UnauthorizedResult();

        IReadOnlyList<PhotoBrouillon>? photos = await _service.GetAsync(
            identity,
            bienId,
            cancellationToken);
        return photos is null
            ? NotFoundResult()
            : Ok(photos.Select(ToDto));
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> AddAsync(
        int bienId,
        [FromForm] AjoutPhotoBrouillonRequestDto request,
        CancellationToken cancellationToken)
    {
        string? identity = GetIdentity();
        if (identity is null) return UnauthorizedResult();

        if (request.Fichier.Length > _configuration.TaillePhotoMaximumOctets)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge, new
            {
                code = "photo_too_large",
                message = "La photo dépasse la taille maximale autorisée."
            });
        }

        await using Stream input = request.Fichier.OpenReadStream();
        using var buffer = new MemoryStream();
        await input.CopyToAsync(buffer, cancellationToken);

        ResultatAjoutPhotoBrouillon result = await _service.AddAsync(
            identity,
            bienId,
            buffer.ToArray(),
            request.Fichier.ContentType,
            request.TexteAlternatif,
            cancellationToken);

        return result.Statut switch
        {
            StatutAjoutPhotoBrouillon.Ajoutee
                when result.Photo is not null =>
                StatusCode(StatusCodes.Status201Created, ToDto(result.Photo)),
            StatutAjoutPhotoBrouillon.BrouillonIntrouvable => NotFoundResult(),
            StatutAjoutPhotoBrouillon.LimiteAtteinte => Conflict(new
            {
                code = "photo_limit_reached",
                message = "Le nombre maximal de photos hors retouches IA est atteint."
            }),
            StatutAjoutPhotoBrouillon.FichierTropVolumineux =>
                StatusCode(StatusCodes.Status413PayloadTooLarge, new
                {
                    code = "photo_too_large",
                    message = "La photo dépasse la taille maximale autorisée."
                }),
            StatutAjoutPhotoBrouillon.FichierInvalide => BadRequest(new
            {
                code = "invalid_photo",
                message = "Le fichier doit être une image JPEG, PNG ou WebP valide."
            }),
            _ => throw new InvalidOperationException(
                "Résultat d’ajout de photo inattendu.")
        };
    }

    [HttpDelete("{photoId:int}")]
    public async Task<IActionResult> DeleteAsync(
        int bienId,
        int photoId,
        CancellationToken cancellationToken)
    {
        string? identity = GetIdentity();
        if (identity is null) return UnauthorizedResult();

        try
        {
            bool deleted = await _service.DeleteAsync(
                identity,
                bienId,
                photoId,
                cancellationToken);
            return deleted ? NoContent() : NotFoundResult();
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(new { code = "invalid_identifier", message = exception.Message });
        }
    }

    [HttpPut("{photoId:int}/texte-alternatif")]
    public async Task<IActionResult> RenameAsync(
        int bienId,
        int photoId,
        [FromBody] ModificationTexteAlternatifPhotoRequestDto request,
        CancellationToken cancellationToken)
    {
        string? identity = GetIdentity();
        if (identity is null) return UnauthorizedResult();

        try
        {
            bool renamed = await _service.RenameAsync(
                identity,
                bienId,
                photoId,
                request.TexteAlternatif,
                cancellationToken);
            return renamed ? NoContent() : NotFoundResult();
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { code = "invalid_photo_label", message = exception.Message });
        }
    }

    [HttpPut("ordre")]
    public async Task<IActionResult> ReorderAsync(
        int bienId,
        [FromBody] OrdrePhotosBrouillonRequestDto request,
        CancellationToken cancellationToken)
    {
        string? identity = GetIdentity();
        if (identity is null) return UnauthorizedResult();

        try
        {
            bool reordered = await _service.ReorderAsync(
                identity,
                bienId,
                request.PhotoIds,
                cancellationToken);
            return reordered ? NoContent() : NotFoundResult();
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { code = "invalid_photo_order", message = exception.Message });
        }
    }

    [HttpPut("{photoId:int}/principale")]
    public async Task<IActionResult> SetMainAsync(
        int bienId,
        int photoId,
        CancellationToken cancellationToken)
    {
        string? identity = GetIdentity();
        if (identity is null) return UnauthorizedResult();

        try
        {
            bool changed = await _service.SetMainAsync(
                identity,
                bienId,
                photoId,
                cancellationToken);
            return changed ? NoContent() : NotFoundResult();
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(new { code = "invalid_identifier", message = exception.Message });
        }
    }

    private string? GetIdentity()
    {
        string? value = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private IActionResult UnauthorizedResult() => Unauthorized(new
    {
        code = "authentication_required",
        message = "Session invalide."
    });

    private IActionResult NotFoundResult() => NotFound(new
    {
        code = "draft_or_photo_not_found",
        message = "Le brouillon ou la photo est introuvable."
    });

    private static PhotoBrouillonResponseDto ToDto(PhotoBrouillon photo) =>
        new(photo.Id, photo.Chemin, photo.Ordre, photo.TexteAlternatif, photo.EstRetoucheeParIa);
}
