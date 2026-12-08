using ImmoSphere.Api.Dtos.Adresses;
using ImmoSphere.Infrastructure.Connectivity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/adresses")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdressesController(BestAddressGeocoder geocodeur) : ControllerBase
{
    [HttpPost("confirmer")]
    public async Task<IActionResult> ConfirmerAsync(
        [FromBody] ConfirmerAdresseRequestDto demande,
        CancellationToken cancellationToken)
    {
        var resultat = await geocodeur.ConfirmerAdresseAsync(
            demande.Rue, demande.Numero, demande.CodePostal,
            demande.Boite, demande.Langue, cancellationToken);

        return MapperResultat(resultat);
    }

    [HttpPost("confirmer-par-identifiant")]
    public async Task<IActionResult> ConfirmerParIdentifiantAsync(
        [FromBody] ConfirmerAdresseParIdentifiantRequestDto demande,
        CancellationToken cancellationToken)
    {
        var resultat = await geocodeur.ConfirmerParIdentifiantAsync(
            demande.IdentifiantBest, demande.Langue, cancellationToken);

        return MapperResultat(resultat);
    }

    private IActionResult MapperResultat(ResultatConfirmationAdresse resultat) => resultat.Statut switch
    {
        StatutConfirmationAdresse.Confirmee =>
            Ok(resultat.AdresseConfirmee),

        StatutConfirmationAdresse.Ambigue =>
            Conflict(new
            {
                code = "adresse_ambigue",
                correspondances = resultat.Correspondances
            }),

        StatutConfirmationAdresse.Introuvable =>
            UnprocessableEntity(new { code = "adresse_introuvable" }),

        StatutConfirmationAdresse.CoordonneesIndisponibles =>
            UnprocessableEntity(new
            {
                code = "coordonnees_indisponibles",
                correspondances = resultat.Correspondances
            }),

        StatutConfirmationAdresse.ServiceIndisponible =>
            StatusCode(503, new { code = "service_adresses_indisponible" }),

        _ => throw new InvalidOperationException("Statut de confirmation inattendu.")
    };
}
