using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Biens;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/biens/{bienId:int}/brouillon")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class BienMediasController : ControllerBase
{
    private readonly IBienMediaService _service;
    private readonly ConfigurationAnnonces _configuration;
    public BienMediasController(IBienMediaService service, ConfigurationAnnonces configuration) { _service = service; _configuration = configuration; }

    [HttpGet("vues-360")]
    public async Task<IActionResult> GetVues360Async(int bienId, CancellationToken cancellationToken)
    {
        string? identity = Identity(); if (identity is null) return UnauthorizedResult();
        IReadOnlyList<Vue360Brouillon>? vues = await _service.GetVues360Async(identity, bienId, cancellationToken);
        return vues is null ? NotFoundResult() : Ok(vues.Select(ToDto));
    }

    [HttpPost("vues-360"), Consumes("multipart/form-data")]
    public async Task<IActionResult> AddVue360Async(int bienId, [FromForm] AjoutVue360RequestDto request, CancellationToken cancellationToken)
    {
        string? identity = Identity(); if (identity is null) return UnauthorizedResult();
        if (request.Fichier.Length > _configuration.TailleVue360MaximumOctets) return StatusCode(413, Error("panorama_too_large", "La vue 360° dépasse la taille maximale autorisée."));
        await using Stream input = request.Fichier.OpenReadStream(); using var buffer = new MemoryStream(); await input.CopyToAsync(buffer, cancellationToken);
        ResultatAjoutVue360 result = await _service.AddVue360Async(identity, bienId, buffer.ToArray(), request.Fichier.ContentType, request.Libelle, request.TexteAlternatif, cancellationToken);
        return result.Statut switch
        {
            StatutDepotMediaBrouillon.Ajoute when result.Vue is not null => StatusCode(201, ToDto(result.Vue)),
            StatutDepotMediaBrouillon.BrouillonIntrouvable => NotFoundResult(),
            StatutDepotMediaBrouillon.LimiteAtteinte => Conflict(Error("panorama_limit_reached", "Le nombre maximal de vues 360° est atteint.")),
            StatutDepotMediaBrouillon.FichierTropVolumineux => StatusCode(413, Error("panorama_too_large", "La vue 360° dépasse la taille maximale autorisée.")),
            StatutDepotMediaBrouillon.FichierInvalide => BadRequest(Error("invalid_panorama", "Le fichier doit être une image JPEG, PNG ou WebP valide.")),
            _ => throw new InvalidOperationException("Résultat d’ajout de vue 360° inattendu.")
        };
    }

    [HttpDelete("vues-360/{vueId:int}")]
    public async Task<IActionResult> DeleteVue360Async(int bienId, int vueId, CancellationToken cancellationToken)
    {
        string? identity = Identity(); if (identity is null) return UnauthorizedResult();
        try { return await _service.DeleteVue360Async(identity, bienId, vueId, cancellationToken) ? NoContent() : NotFoundResult(); }
        catch (ArgumentOutOfRangeException e) { return BadRequest(Error("invalid_identifier", e.Message)); }
    }

    [HttpPut("vues-360/{vueId:int}/libelle")]
    public async Task<IActionResult> RenameVue360Async(
        int bienId,
        int vueId,
        ModificationLibelleVue360RequestDto request,
        CancellationToken cancellationToken)
    {
        string? identity = Identity(); if (identity is null) return UnauthorizedResult();
        try
        {
            bool renamed = await _service.RenameVue360Async(
                identity, bienId, vueId, request.Libelle, cancellationToken);
            return renamed ? NoContent() : NotFoundResult();
        }
        catch (ArgumentException e)
        {
            return BadRequest(Error("invalid_panorama_label", e.Message));
        }
    }

    [HttpPut("vues-360/ordre")]
    public async Task<IActionResult> ReorderVues360Async(int bienId, OrdreVues360RequestDto request, CancellationToken cancellationToken)
    {
        string? identity = Identity(); if (identity is null) return UnauthorizedResult();
        try { return await _service.ReorderVues360Async(identity, bienId, request.VueIds, cancellationToken) ? NoContent() : NotFoundResult(); }
        catch (ArgumentException e) { return BadRequest(Error("invalid_panorama_order", e.Message)); }
    }

    [HttpGet("peb")]
    public async Task<IActionResult> GetPebAsync(int bienId, CancellationToken cancellationToken)
    {
        string? identity = Identity(); if (identity is null) return UnauthorizedResult();
        FichierPebBrouillon? peb = await _service.GetPebAsync(identity, bienId, cancellationToken);
        return peb is null ? NotFoundResult() : Ok(new { url = peb.Chemin });
    }

    [HttpPut("peb"), Consumes("multipart/form-data")]
    public async Task<IActionResult> ReplacePebAsync(int bienId, [FromForm] DepotPebRequestDto request, CancellationToken cancellationToken)
    {
        string? identity = Identity(); if (identity is null) return UnauthorizedResult();
        if (request.Fichier.Length > _configuration.TaillePebMaximumOctets) return StatusCode(413, Error("peb_too_large", "Le certificat PEB dépasse la taille maximale autorisée."));
        await using Stream input = request.Fichier.OpenReadStream(); using var buffer = new MemoryStream(); await input.CopyToAsync(buffer, cancellationToken);
        ResultatDepotPeb result = await _service.ReplacePebAsync(identity, bienId, buffer.ToArray(), request.Fichier.ContentType, cancellationToken);
        return result.Statut switch
        {
            StatutDepotMediaBrouillon.Ajoute => Ok(new { url = result.Chemin }),
            StatutDepotMediaBrouillon.BrouillonIntrouvable => NotFoundResult(),
            StatutDepotMediaBrouillon.FichierTropVolumineux => StatusCode(413, Error("peb_too_large", "Le certificat PEB dépasse la taille maximale autorisée.")),
            StatutDepotMediaBrouillon.FichierInvalide => BadRequest(Error("invalid_peb", "Le certificat PEB doit être un fichier PDF valide.")),
            _ => throw new InvalidOperationException("Résultat de dépôt PEB inattendu.")
        };
    }

    [HttpDelete("peb")]
    public async Task<IActionResult> DeletePebAsync(int bienId, CancellationToken cancellationToken)
    {
        string? identity = Identity(); if (identity is null) return UnauthorizedResult();
        return await _service.DeletePebAsync(identity, bienId, cancellationToken) ? NoContent() : NotFoundResult();
    }

    [HttpGet("documents-additionnels")]
    public async Task<IActionResult> GetDocumentsAdditionnelsAsync(int bienId, CancellationToken cancellationToken)
    {
        string? identity = Identity(); if (identity is null) return UnauthorizedResult();
        IReadOnlyList<DocumentAdditionnelBrouillon>? documents = await _service.GetDocumentsAdditionnelsAsync(identity, bienId, cancellationToken);
        return documents is null ? NotFoundResult() : Ok(documents.Select(ToDto));
    }

    [HttpPost("documents-additionnels"), Consumes("multipart/form-data")]
    public async Task<IActionResult> AddDocumentAdditionnelAsync(int bienId, [FromForm] DepotPebRequestDto request, CancellationToken cancellationToken)
    {
        string? identity = Identity(); if (identity is null) return UnauthorizedResult();
        if (request.Fichier.Length > _configuration.TailleDocumentAdditionnelMaximumOctets)
            return StatusCode(413, Error("additional_document_too_large", "Le document dépasse la taille maximale autorisée."));
        await using Stream input = request.Fichier.OpenReadStream();
        using var buffer = new MemoryStream();
        await input.CopyToAsync(buffer, cancellationToken);
        ResultatAjoutDocumentAdditionnel result = await _service.AddDocumentAdditionnelAsync(
            identity, bienId, buffer.ToArray(), request.Fichier.ContentType, request.Fichier.FileName, cancellationToken);
        return result.Statut switch
        {
            StatutDepotMediaBrouillon.Ajoute when result.Document is not null => StatusCode(201, ToDto(result.Document)),
            StatutDepotMediaBrouillon.BrouillonIntrouvable => NotFoundResult(),
            StatutDepotMediaBrouillon.LimiteAtteinte => Conflict(Error("additional_document_limit_reached", "Le nombre maximal de 20 documents additionnels est atteint.")),
            StatutDepotMediaBrouillon.FichierTropVolumineux => StatusCode(413, Error("additional_document_too_large", "Le document dépasse la taille maximale autorisée.")),
            StatutDepotMediaBrouillon.FichierInvalide => BadRequest(Error("invalid_additional_document", "Le document doit être un fichier PDF valide.")),
            _ => throw new InvalidOperationException("Résultat d’ajout de document additionnel inattendu.")
        };
    }

    [HttpDelete("documents-additionnels/{documentId:int}")]
    public async Task<IActionResult> DeleteDocumentAdditionnelAsync(int bienId, int documentId, CancellationToken cancellationToken)
    {
        string? identity = Identity(); if (identity is null) return UnauthorizedResult();
        try
        {
            return await _service.DeleteDocumentAdditionnelAsync(identity, bienId, documentId, cancellationToken)
                ? NoContent()
                : NotFoundResult();
        }
        catch (ArgumentOutOfRangeException e)
        {
            return BadRequest(Error("invalid_identifier", e.Message));
        }
    }

    private string? Identity() => User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value is { Length: > 0 } value ? value : null;
    private IActionResult UnauthorizedResult() => Unauthorized(Error("authentication_required", "Session invalide."));
    private IActionResult NotFoundResult() => NotFound(Error("draft_or_media_not_found", "Le brouillon ou le média est introuvable."));
    private static object Error(string code, string message) => new { code, message };
    private static Vue360BrouillonResponseDto ToDto(Vue360Brouillon vue) => new(vue.Id, vue.Libelle, vue.Chemin, vue.Ordre, vue.TexteAlternatif);
    private static DocumentAdditionnelResponseDto ToDto(DocumentAdditionnelBrouillon document) =>
        new(document.Id, document.Nom, document.Chemin, document.TypeMime, document.TailleOctets, document.Ordre);
}
