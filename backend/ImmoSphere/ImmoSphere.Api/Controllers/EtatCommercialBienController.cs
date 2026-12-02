using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Biens;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/biens/{id:int}/etat-commercial")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
    Roles = RoleNames.ProprietaireParticulier + ","
        + RoleNames.AgentImmobilier + ","
        + RoleNames.AgentGestionnaire)]
public sealed class EtatCommercialBienController(
    IEtatCommercialBienService service)
    : ControllerBase
{
    [HttpGet]
    public Task<IActionResult> ConsulterAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var resultat = await service.ConsulterAsync(
                identityUserId,
                id,
                cancellationToken);

            return MapResultat(resultat);
        });
    }

    [HttpPut]
    public Task<IActionResult> ModifierAsync(
        int id,
        [FromBody] ChangementEtatCommercialBienRequestDto request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var resultat = await service.ModifierAsync(
                identityUserId,
                id,
                request.NouvelEtat,
                request.DateFinOption,
                cancellationToken);

            return MapResultat(resultat);
        });
    }
    
    [HttpGet("/api/biens/mes-etats-commerciaux")]
    public Task<IActionResult> ListerMesBiensAsync(
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var biens = await service.ListerMesBiensAsync(
                identityUserId,
                cancellationToken);

            return Ok(biens);
        });
    }

    private async Task<IActionResult> ExecuteAsync(
        Func<string, Task<IActionResult>> action)
    {
        var identityUserId =
            User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Unauthorized();
        }

        try
        {
            return await action(identityUserId);
        }
        catch (ArgumentOutOfRangeException)
        {
            return BadRequest(new
            {
                code = "invalid_property_id",
                message = "L'identifiant du bien est invalide."
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }

    private IActionResult MapResultat(
        ResultatChangementEtatBien resultat)
    {
        if (
            resultat.Statut == StatutChangementEtatBien.Consulte
            && resultat.Bien is not null)
        {
            return Ok(ToDto(resultat.Bien));
        }

        if (
            resultat.Statut == StatutChangementEtatBien.Modifie
            && resultat.Bien is not null)
        {
            return Ok(
                new ChangementEtatCommercialBienResponseDto(
                    ToDto(resultat.Bien),
                    resultat.NombreRendezVousAnnules,
                    resultat.NombreDisponibilitesSupprimees));
        }

        var (statusCode, code, message) =
            resultat.Statut switch
            {
                StatutChangementEtatBien.Introuvable =>
                    (404, "property_not_found",
                        "Le bien est introuvable."),

                StatutChangementEtatBien.Interdit =>
                    (403, "access_denied",
                        "Vous ne pouvez pas modifier ce bien."),

                StatutChangementEtatBien.UtilisateurIntrouvable =>
                    (403, "user_profile_not_found",
                        "Profil utilisateur introuvable."),

                StatutChangementEtatBien.AnnonceNonEligible =>
                    (409, "listing_not_eligible",
                        "L'état de cette annonce ne peut pas être modifié."),

                StatutChangementEtatBien.EtatInvalide =>
                    (400, "invalid_commercial_status",
                        "L'état commercial est invalide."),

                StatutChangementEtatBien.TypeTransactionInvalide =>
                    (409, "invalid_transaction_type",
                        "Le type de transaction est invalide."),

                StatutChangementEtatBien.EtatIncompatible =>
                    (400, "incompatible_commercial_status",
                        "L'état est incompatible avec le type de transaction."),

                StatutChangementEtatBien.EtatIdentique =>
                    (409, "same_commercial_status",
                        "Le bien possède déjà cet état."),

                StatutChangementEtatBien.DateFinOptionInvalide =>
                    (400, "invalid_option_end_date",
                        "La date de fin d'option doit être future."),

                StatutChangementEtatBien.DateFinOptionNonAutorisee =>
                    (400, "option_end_date_not_allowed",
                        "La date de fin est réservée aux biens sous option."),

                StatutChangementEtatBien.EtatReferenceIntrouvable =>
                    (500, "commercial_status_not_configured",
                        "L'état commercial n'est pas configuré."),

                StatutChangementEtatBien.ClotureIncoherente =>
                    (409, "commercial_closure_conflict",
                        "Impossible de clôturer le bien en raison "
                        + "d'une incohérence dans les rendez-vous "
                        + "ou les disponibilités associés."),

                _ => throw new InvalidOperationException(
                    "Résultat inattendu du changement d'état.")
            };

        return StatusCode(statusCode, new
        {
            code,
            message
        });
    }

    private static EtatCommercialBienResponseDto ToDto(
        EtatCommercialBienResume bien)
    {
        return new EtatCommercialBienResponseDto(
            bien.BienId,
            bien.TitreBien,
            bien.TypeTransaction,
            bien.EtatActuel,
            bien.DateFinOption,
            bien.ModifieLeUtc,
            bien.EtatsAutorises,
            bien.NombreRendezVousAVenir);
    }
}