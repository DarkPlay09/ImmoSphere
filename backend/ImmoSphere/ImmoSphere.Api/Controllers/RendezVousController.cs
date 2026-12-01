using System.IdentityModel.Tokens.Jwt;

using ImmoSphere.Api.Dtos.RendezVous;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/rendez-vous")]
[Authorize(
    AuthenticationSchemes =
        JwtBearerDefaults.AuthenticationScheme)]
public sealed class RendezVousController : ControllerBase
{
    private readonly IRendezVousService _service;

    public RendezVousController(
        IRendezVousService service)
    {
        _service = service;
    }

    // ==========================================
    // CRÉATION D'UNE DEMANDE DE VISITE
    // ==========================================

    [HttpPost]
    public Task<IActionResult> CreateAsync(
        [FromBody] CreationRendezVousRequestDto request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var result = await _service.CreateAsync(
                identityUserId,
                request.BienId,
                request.DisponibiliteId,
                cancellationToken);

            return MapCreationResult(result);
        });
    }

    // ==========================================
    // RENDEZ-VOUS DEMANDÉS PAR L'UTILISATEUR
    // ==========================================

    [HttpGet("mes-demandes")]
    public Task<IActionResult> GetMesDemandesAsync(
        CancellationToken cancellationToken,
        [FromQuery] bool aVenir = false)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var rendezVous =
                await _service.GetMesDemandesAsync(
                    identityUserId,
                    cancellationToken);

            return Ok(FiltrerRendezVous(rendezVous, aVenir)
                .Select(ToDto)
                .ToList());
        });
    }

    // ==========================================
    // DEMANDES REÇUES PAR L'ANNONCEUR
    // ==========================================

    [HttpGet("recus")]
    public Task<IActionResult> GetDemandesRecuesAsync(
        CancellationToken cancellationToken,
        [FromQuery] bool aVenir = false)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var rendezVous =
                await _service.GetDemandesRecuesAsync(
                    identityUserId,
                    cancellationToken);

            return Ok(FiltrerRendezVous(rendezVous, aVenir)
                .Select(ToDto)
                .ToList());
        });
    }

    // ==========================================
    // ACCEPTATION D'UNE DEMANDE
    // ==========================================

    [HttpPut("{id:int}/accepter")]
    public Task<IActionResult> AccepterAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var result = await _service.AccepterAsync(
                identityUserId,
                id,
                cancellationToken);

            return MapTraitementResult(result);
        });
    }

    // ==========================================
    // REFUS D'UNE DEMANDE
    // ==========================================

    [HttpPut("{id:int}/refuser")]
    public Task<IActionResult> RefuserAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var result = await _service.RefuserAsync(
                identityUserId,
                id,
                cancellationToken);

            return MapTraitementResult(result);
        });
    }

    private static IEnumerable<RendezVousResume> FiltrerRendezVous(
        IEnumerable<RendezVousResume> rendezVous,
        bool aVenir)
    {
        if (!aVenir)
        {
            return rendezVous;
        }

        var maintenant = DateTime.UtcNow;

        return rendezVous
            .Where(r =>
                r.DateHeureUtc > maintenant
                && (r.Statut == StatutsRendezVous.Propose
                    || r.Statut == StatutsRendezVous.Accepte))
            .OrderBy(r => r.DateHeureUtc)
            .ThenBy(r => r.Id);
    }

    // ==========================================
    // AUTHENTIFICATION ET ERREURS COMMUNES
    // ==========================================

    private async Task<IActionResult> ExecuteAsync(
        Func<string, Task<IActionResult>> action)
    {
        var identityUserId = User.FindFirst(
            JwtRegisteredClaimNames.Sub)?.Value;

        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Unauthorized(new
            {
                code = "authentication_required",
                message = "Session invalide."
            });
        }

        try
        {
            return await action(identityUserId);
        }
        catch (UnauthorizedAccessException exception)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new
                {
                    code = "access_denied",
                    message = exception.Message
                });
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(new
            {
                code = "invalid_identifier",
                message = exception.Message
            });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new
            {
                code = "resource_not_found",
                message = exception.Message
            });
        }
    }

    // ==========================================
    // CONVERSION DU RÉSULTAT DE CRÉATION
    // ==========================================

    private IActionResult MapCreationResult(
        ResultatCreationRendezVous result)
    {
        return result.Statut switch
        {
            StatutCreationRendezVous.Cree
                when result.RendezVousId is int id =>
                StatusCode(
                    StatusCodes.Status201Created,
                    new CreationRendezVousResponseDto(
                        id,
                        StatutsRendezVous.Propose)),

            StatutCreationRendezVous.BienIntrouvable =>
                NotFound(new
                {
                    code = "property_not_found",
                    message = "Le bien est introuvable."
                }),

            StatutCreationRendezVous.CreneauIntrouvable =>
                NotFound(new
                {
                    code = "slot_not_found",
                    message = "Le créneau est introuvable."
                }),

            StatutCreationRendezVous.CreneauIndisponible =>
                Conflict(new
                {
                    code = "slot_unavailable",
                    message = "Ce créneau n'est plus disponible."
                }),

            StatutCreationRendezVous.DemandeurIntrouvable =>
                StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        code = "user_profile_not_found",
                        message = "Profil utilisateur introuvable."
                    }),

            StatutCreationRendezVous.AnnonceurIndisponible =>
                Conflict(new
                {
                    code = "advertiser_unavailable",
                    message = "Ce bien ne permet pas de réservation."
                }),

            StatutCreationRendezVous.PropreBien =>
                StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        code = "own_property",
                        message = "Vous ne pouvez pas réserver "
                            + "une visite de votre propre bien."
                    }),

            _ => throw new InvalidOperationException(
                "Résultat de création inattendu.")
        };
    }

    // ==========================================
    // CONVERSION DU RÉSULTAT DE TRAITEMENT
    // ==========================================

    private IActionResult MapTraitementResult(
        StatutTraitementRendezVous result)
    {
        return result switch
        {
            StatutTraitementRendezVous.Traite =>
                NoContent(),

            StatutTraitementRendezVous.Introuvable =>
                NotFound(new
                {
                    code = "appointment_not_found",
                    message = "Le rendez-vous est introuvable."
                }),

            StatutTraitementRendezVous.Interdit =>
                StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        code = "access_denied",
                        message = "Vous ne pouvez pas traiter "
                            + "ce rendez-vous."
                    }),

            StatutTraitementRendezVous.DemandeurIntrouvable =>
                StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        code = "user_profile_not_found",
                        message = "Profil utilisateur introuvable."
                    }),

            StatutTraitementRendezVous.EtatInvalide =>
                Conflict(new
                {
                    code = "invalid_appointment_state",
                    message = "Le rendez-vous ne peut plus "
                        + "être traité."
                }),

            StatutTraitementRendezVous.CreneauIndisponible =>
                Conflict(new
                {
                    code = "slot_unavailable",
                    message = "Le créneau associé "
                        + "n'est plus disponible."
                }),

            _ => throw new InvalidOperationException(
                "Résultat de traitement inattendu.")
        };
    }

    // ==========================================
    // CONVERSION DOMAIN VERS DTO
    // ==========================================

    private static RendezVousResponseDto ToDto(
        RendezVousResume rendezVous)
    {
        return new RendezVousResponseDto(
            rendezVous.Id,
            rendezVous.BienId,
            rendezVous.TitreBien,
            rendezVous.DisponibiliteId,
            rendezVous.DateHeureUtc,
            rendezVous.DureeMinutes,
            rendezVous.Statut,
            rendezVous.PrenomDemandeur,
            rendezVous.NomDemandeur,
            rendezVous.PrenomAnnonceur,
            rendezVous.NomAnnonceur,
            rendezVous.ImagePrincipale,
            rendezVous.TypeBien,
            rendezVous.Localite,
            rendezVous.CodePostal,
            rendezVous.Rue,
            rendezVous.Numero);
    }
}