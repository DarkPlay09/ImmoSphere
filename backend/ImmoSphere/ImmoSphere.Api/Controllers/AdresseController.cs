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
    [HttpGet("suggestions")]
    public async Task<IActionResult> SuggererAsync(
        [FromQuery] SuggestionsRuesQueryDto demande, CancellationToken cancellationToken)
    {
        if (demande.Rue.Trim().Length < 2)
            return BadRequest(new { code = "recherche_rue_trop_courte" });

        var suggestions = await geocodeur.SuggererRuesAsync(
            demande.CodePostal, demande.Rue, demande.Langue, cancellationToken);

        return suggestions is null ? ServiceAdressesIndisponible() : Ok(suggestions);
    }

    [HttpPost("confirmer")]
    public async Task<IActionResult> ConfirmerAsync(
        [FromBody] ConfirmerAdresseRequestDto demande,
        CancellationToken cancellationToken)
    {
        var resultat = await geocodeur.ConfirmerAdresseAsync(
            demande.Rue, demande.Numero, demande.CodePostal,
            demande.Boite, demande.Langue, demande.IdentifiantRueBest, cancellationToken);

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
            ServiceAdressesIndisponible(),

        _ => throw new InvalidOperationException("Statut de confirmation inattendu.")
    };

    private ObjectResult ServiceAdressesIndisponible() =>
        StatusCode(StatusCodes.Status503ServiceUnavailable, new { code = "service_adresses_indisponible" });
}
