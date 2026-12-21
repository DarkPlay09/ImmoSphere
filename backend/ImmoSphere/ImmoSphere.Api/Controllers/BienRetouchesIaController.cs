using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using ImmoSphere.Domain.Services;
using System.Text.Json;
using ImmoSphere.Api.Dtos.Biens;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Cloudinary;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/biens/{bienId:int:min(1)}/brouillon/photos/{photoId:int:min(1)}/retouches-ia")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BienRetouchesIaController(
    RetouchePhotoIaService service,
    IVerificationAccesPremiumService accesPremium) : ControllerBase
{
    private const string SuiviRoute = "SuiviRetouchePhotoIa";
    private const string ApercuRoute = "ApercuRetouchePhotoIa";

    // La preuve lie la variante au compte et aux octets générés, sans créer de brouillon.
    private static IDataProtector Proof(IDataProtectionProvider provider, string identity, byte[] content) =>
        provider.CreateProtector("RetoucheLocale.v1", identity, Convert.ToHexString(SHA256.HashData(content)));

    [HttpPost("~/api/biens/retouches-ia/locales")]
    [EnableRateLimiting("retouches-ia")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public Task<IActionResult> GenerateLocalAsync([FromForm] IFormFile fichier,
        [FromForm] LancerRetouchePhotoIaRequest request, [FromServices] IDataProtectionProvider provider,
        CancellationToken cancellationToken) => RunAsync(async identity =>
    {
        if (fichier.Length is <= 0 or > 10 * 1024 * 1024) return BadRequest();
        using var buffer = new MemoryStream();
        await fichier.CopyToAsync(buffer, cancellationToken);
        var content = buffer.ToArray();
        if (ImageRaster.DetecterExtension(content, fichier.ContentType) is null) return BadRequest();
        var preview = await service.GenerateLocalAsync(content, fichier.ContentType,
            ConstructeurPromptRetoucheIa.Construire(request), cancellationToken);
        var proof = Proof(provider, identity, preview.Content).Protect(Guid.NewGuid().ToString());
        return Ok(new { proof, preview.Content, preview.ContentType });
    }, cancellationToken);

    [HttpPost("accepter-locale")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public Task<IActionResult> AcceptLocalAsync(int bienId, int photoId, [FromForm] IFormFile fichier,
        [FromForm] string proof, [FromServices] IDataProtectionProvider provider,
        CancellationToken cancellationToken) => RunAsync(async identity =>
    {
        if (fichier.Length is <= 0 or > 10 * 1024 * 1024 || proof.Length > 512) return BadRequest();
        using var buffer = new MemoryStream();
        await fichier.CopyToAsync(buffer, cancellationToken);
        var content = buffer.ToArray();
        Guid id;
        try { id = Guid.Parse(Proof(provider, identity, content).Unprotect(proof)); }
        catch (CryptographicException) { return BadRequest(); }
        var photo = await service.AcceptLocalAsync(identity, bienId, photoId, id,
            new CloudinaryPreview(content, fichier.ContentType), cancellationToken);
        return Ok(new PhotoBrouillonResponseDto(
            photo.Id, photo.Chemin, photo.Ordre, photo.TexteAlternatif, photo.EstRetoucheeParIa));
    }, cancellationToken);

    [HttpPost]
    [EnableRateLimiting("retouches-ia")]
    public Task<IActionResult> StartAsync(int bienId, int photoId, LancerRetouchePhotoIaRequest request,
        CancellationToken cancellationToken) =>
        RunAsync(async identity =>
        {
            SuiviRetouchePhotoIa retouche = await service.StartAsync(
                identity, bienId, photoId, ConstructeurPromptRetoucheIa.Construire(request), cancellationToken);
            return AcceptedAtRoute(SuiviRoute, new { bienId, photoId, retoucheId = retouche.Id },
                ToDto(retouche, bienId, photoId));
        }, cancellationToken);

    [HttpGet("{retoucheId:guid}", Name = SuiviRoute)]
    public Task<IActionResult> GetAsync(int bienId, int photoId, Guid retoucheId, CancellationToken cancellationToken) =>
        RunAsync(async identity => Ok(ToDto(
            await service.GetAsync(identity, bienId, photoId, retoucheId, cancellationToken), bienId, photoId)),
            cancellationToken);

    [HttpGet("{retoucheId:guid}/apercu", Name = ApercuRoute)]
    public Task<IActionResult> GetPreviewAsync(int bienId, int photoId, Guid retoucheId,
        CancellationToken cancellationToken) =>
        RunAsync(async identity =>
        {
            var preview = await service.GetPreviewAsync(identity, bienId, photoId, retoucheId, cancellationToken);
            return File(preview.Content, preview.ContentType);
        }, cancellationToken);

    [HttpPost("{retoucheId:guid}/accepter")]
    public Task<IActionResult> AcceptAsync(int bienId, int photoId, Guid retoucheId,
        CancellationToken cancellationToken) =>
        RunAsync(async identity =>
        {
            PhotoBrouillon photo = await service.AcceptAsync(identity, bienId, photoId, retoucheId, cancellationToken);
            return Ok(new PhotoBrouillonResponseDto(
                photo.Id, photo.Chemin, photo.Ordre, photo.TexteAlternatif, photo.EstRetoucheeParIa));
        }, cancellationToken);

    private object ToDto(SuiviRetouchePhotoIa retouche, int bienId, int photoId) => new
    {
        id = retouche.Id,
        statut = retouche.Statut.ToString(),
        apercuExpireLeUtc = retouche.ApercuExpireLeUtc,
        apercuUrl = retouche.Statut == StatutRetouchePhotoIa.Terminee
            ? Url.RouteUrl(ApercuRoute, new { bienId, photoId, retoucheId = retouche.Id })
            : null,
        photoAccepteeId = retouche.PhotoAccepteeId
    };

    private async Task<IActionResult> RunAsync(Func<string, Task<IActionResult>> action,
        CancellationToken cancellationToken)
    {
        string? identity = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identity))
        {
            return Unauthorized(new { code = "authentication_required", message = "Session invalide." });
        }

        if (!await accesPremium.PeutModifierLesImagesParIaAsync(identity, cancellationToken))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiError(
                ApiErrorCodes.PremiumRequired,
                "Un abonnement Premium actif est requis pour modifier les photos par IA."));
        }

        try
        {
            return await action(identity);
        }
        catch (RetouchePhotoIaException ex)
        {
            return StatusCode((int)ex.Status, new { code = ex.Code, message = ex.Message });
        }
        catch (OptionsValidationException)
        {
            return StatusCode(503, new { code = "image_editor_unavailable", message = "L’éditeur IA est indisponible." });
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return StatusCode(503, new { code = "cloudinary_rate_limited", message = "Réessaie dans quelques instants." });
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return StatusCode(504, new { code = "cloudinary_timeout", message = "Le traitement a pris trop de temps." });
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidDataException or JsonException)
        {
            return StatusCode(502, new { code = "image_editor_error", message = "Impossible de traiter cette photo." });
        }
        catch (FileNotFoundException)
        {
            return NotFound(new { code = "photo_file_not_found", message = "Le fichier de la photo est introuvable." });
        }
        catch (DirectoryNotFoundException)
        {
            return NotFound(new { code = "photo_file_not_found", message = "Le fichier de la photo est introuvable." });
        }
    }
}
