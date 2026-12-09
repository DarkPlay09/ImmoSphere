using System.IdentityModel.Tokens.Jwt;
using System.IO.Compression;
using ImmoSphere.Api.Dtos.Notaries;
using ImmoSphere.Api.Mappers;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Notaries;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/notaries")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RoleNames.Notaire)]
public class NotaryCaseController(INotaryCaseService service, ILogger<NotaryCaseController> logger) : ControllerBase
{
    [HttpGet("clients")]
    public Task<IActionResult> GetClientsAsync() => ExecuteAsync(async id =>
        Ok(NotaryCaseResponseMapper.Clients(await service.GetCasesAsync(id), await service.CountPendingRequestsAsync(id))));

    [HttpGet("clients/{clientId}")]
    public Task<IActionResult> GetClientAsync(string clientId) => ExecuteAsync(async id =>
        Ok(NotaryCaseResponseMapper.ClientDetail(await service.GetClientCasesAsync(id, clientId))));

    [HttpGet("cases")]
    public Task<IActionResult> GetCasesAsync() => ExecuteAsync(async id =>
        Ok(NotaryCaseResponseMapper.Cases(await service.GetCasesAsync(id))));

    [HttpGet("cases/{caseId:guid}")]
    public Task<IActionResult> GetCaseAsync(Guid caseId) => ExecuteAsync(async id =>
        Ok(NotaryCaseResponseMapper.Detail(await service.GetCaseAsync(id, caseId))));

    [HttpGet("cases/{caseId:guid}/documents/download")]
    public Task<IActionResult> DownloadAsync(Guid caseId, [FromQuery] string[]? documentIds,
        [FromQuery] bool archive = false) => ExecuteAsync(async id =>
    {
        if (documentIds is null || documentIds.Length == 0 || documentIds.Length > 20)
            return BadRequest(new { message = "Sélectionnez au moins un document (maximum 20)." });
        var files = new List<ImmoSphere.Domain.Core.Notaries.NotaryCaseFile>();
        foreach (var documentId in documentIds.Distinct())
            files.Add(await service.GetDocumentAsync(id, caseId, documentId));
        Response.Headers.CacheControl = "no-store";
        if (files.Count == 1 && !archive)
            return File(files[0].Content, "application/pdf", files[0].Name);
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var file in files)
            {
                using var entry = zip.CreateEntry(file.Name).Open();
                await entry.WriteAsync(file.Content);
            }
        }
        return File(buffer.ToArray(), "application/zip", $"dossier-{caseId}.zip");
    });

    [HttpPost("cases/{caseId:guid}/documents/email")]
    public Task<IActionResult> SendDocumentsAsync(Guid caseId, [FromBody] NotaryDocumentEmailRequestDto request,
        [FromServices] INotaryDocumentEmailService emailService) => ExecuteAsync(async id =>
    {
        await emailService.SendAsync(id, caseId, request.DocumentIds, request.Recipients, request.Subject, request.Message);
        return NoContent();
    });

    private async Task<IActionResult> ExecuteAsync(Func<string, Task<IActionResult>> action)
    {
        var id = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(id)) return Unauthorized(new { message = "Session invalide." });
        try
        {
            return await action(id);
        }
        catch (ArgumentException e) { return BadRequest(new { message = e.Message }); }
        catch (UnauthorizedAccessException e) { return StatusCode(403, new { message = e.Message }); }
        catch (KeyNotFoundException e) { return NotFound(new { message = e.Message }); }
        catch (Exception e)
        {
            logger.LogError(e, "Erreur serveur lors du traitement d'un dossier notaire");
            return Problem("Une erreur interne est survenue.");
        }
    }
}
