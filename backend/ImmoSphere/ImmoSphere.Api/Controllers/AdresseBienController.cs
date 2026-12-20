using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Adresses;
using ImmoSphere.Api.Errors;
using ImmoSphere.Api.Services;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Connectivity;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdresseBienController(AdresseBienRepository repository, BestAddressGeocoder geocodeur,
    VerificationCouvertureApresPublication verificationCouverture) : ControllerBase
{
    [HttpPut("/api/biens/{id:int:min(1)}/adresse")]
    public async Task<IActionResult> EnregistrerBien(
        int id, [FromBody] ConfirmerAdresseParIdentifiantRequestDto demande, CancellationToken token)
    {
        string? utilisateurId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(utilisateurId)) return Unauthorized();

        var bien = await repository.TrouverBienAsync(utilisateurId, id, token);
        if (bien is null) return NotFound();
        if (bien.EtatVente?.Libelle == EtatsCommerciauxBien.Vendu)
            return Conflict(new ApiError(ApiErrorCodes.BienSoldNotEditable, "Un bien vendu ne peut pas être modifié."));

        var resultat = await geocodeur.ConfirmerParIdentifiantAsync(demande.IdentifiantBest, demande.Langue, token);
        if (resultat.AdresseConfirmee is { } adresse)
        {
            try
            {
                if (await repository.EnregistrerAsync(bien, adresse, token))
                    verificationCouverture.Planifier(id);
                return Ok(adresse);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { code = "adresse_modification_concurrente" });
            }
        }

        return resultat.Statut switch
        {
            StatutConfirmationAdresse.ServiceIndisponible => StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { code = "service_adresses_indisponible" }),
            StatutConfirmationAdresse.CoordonneesIndisponibles => UnprocessableEntity(new { code = "coordonnees_indisponibles" }),
            _ => UnprocessableEntity(new { code = "adresse_introuvable" })
        };
    }
}
