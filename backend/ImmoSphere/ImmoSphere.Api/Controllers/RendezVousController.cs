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
    
    [HttpPost("{id:int}/modifications")]
    public Task<IActionResult> ProposerModificationAsync(
        int id,
        [FromBody] PropositionModificationRendezVousRequestDto request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var result = await _service.ProposerModificationAsync(
                identityUserId,
                id,
                request.NouvelleDisponibiliteId,
                cancellationToken);

            return MapPropositionModificationResult(result);
        });
    }
    
    [HttpGet("{id:int}/modifications")]
    public Task<IActionResult> ConsulterModificationsAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var resultat =
                await _service.ConsulterModificationsAsync(
                    identityUserId,
                    id,
                    cancellationToken);

            var demandes = resultat.Demandes
                .Select(demande => new
                {
                    modification = ToModificationDto(demande),

                    estInitiateur =
                        demande.InitiateurId == resultat.UtilisateurId,

                    peutRepondre =
                        demande.DestinataireId == resultat.UtilisateurId
                        && demande.Statut ==
                        StatutDemandeModificationRendezVous.EnAttente
                        && resultat.MaintenantUtc < demande.ExpireLeUtc
                })
                .ToList();

            return Ok(demandes);
        });
    }
    
    [HttpPut("{id:int}/modifications/{modificationId:int}/accepter")]
    public Task<IActionResult> AccepterModificationAsync(
        int id,
        int modificationId,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var resultat =
                await _service.TraiterModificationAsync(
                    identityUserId,
                    id,
                    modificationId,
                    true,
                    cancellationToken);

            return MapTraitementModificationResult(resultat);
        });
    }
    
    [HttpPut("{id:int}/modifications/{modificationId:int}/refuser")]
    public Task<IActionResult> RefuserModificationAsync(
        int id,
        int modificationId,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var resultat =
                await _service.TraiterModificationAsync(
                    identityUserId,
                    id,
                    modificationId,
                    false,
                    cancellationToken);

            return MapTraitementModificationResult(resultat);
        });
    }
    
    [HttpPut("{id:int}/annuler")]
    public Task<IActionResult> AnnulerAsync(
        int id,
        [FromBody] AnnulationRendezVousRequestDto request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var resultat = await _service.AnnulerAsync(
                identityUserId,
                id,
                request.Motif,
                cancellationToken);

            return MapAnnulationResult(resultat);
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
            
            StatutCreationRendezVous.BienIndisponible =>
                Conflict(new
                {
                    code = "property_unavailable",
                    message = "Ce bien n'est plus disponible à la visite."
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
            rendezVous.Numero,
            rendezVous.ModificationEnAttente);
    }
    
    private IActionResult MapPropositionModificationResult(
    ResultatPropositionModification result)
{
    if (result.Statut == StatutPropositionModification.Creee
        && result.Demande is not null)
    {
        return StatusCode(
            StatusCodes.Status201Created,
            ToModificationDto(result.Demande));
    }

    var (statusCode, code, message) = result.Statut switch
    {
        StatutPropositionModification.DemandeurIntrouvable =>
            (403, "user_profile_not_found",
                "Profil utilisateur introuvable."),

        StatutPropositionModification.RendezVousIntrouvable =>
            (404, "appointment_not_found",
                "Le rendez-vous est introuvable."),

        StatutPropositionModification.Interdit =>
            (403, "access_denied",
                "Vous ne pouvez pas modifier ce rendez-vous."),

        StatutPropositionModification.RendezVousNonConfirme =>
            (409, "appointment_not_confirmed",
                "Seul un rendez-vous confirmé peut être modifié."),

        StatutPropositionModification.DemandeDejaEnCours =>
            (409, "modification_already_pending",
                "Une demande de modification est déjà en cours."),

        StatutPropositionModification.DelaiModificationDepasse =>
            (409, "modification_deadline_exceeded",
                "Il est trop tard pour modifier ce rendez-vous."),

        StatutPropositionModification.CreneauIdentique =>
            (409, "same_slot",
                "Veuillez sélectionner un autre créneau."),

        StatutPropositionModification.NouveauCreneauTropProche =>
            (409, "new_slot_too_close",
                "Le nouveau créneau est trop proche."),

        StatutPropositionModification.CreneauIntrouvable =>
            (404, "slot_not_found",
                "Le créneau est introuvable pour ce bien."),

        StatutPropositionModification.CreneauIndisponible =>
            (409, "slot_unavailable",
                "Ce créneau n'est plus disponible."),

        StatutPropositionModification.EtatInvalide =>
            (409, "invalid_appointment_state",
                "Le rendez-vous ne peut pas être modifié."),

        _ => throw new InvalidOperationException(
            "Résultat de modification inattendu.")
    };

    return StatusCode(statusCode, new { code, message });
}

private static DemandeModificationRendezVousResponseDto ToModificationDto(
    DemandeModificationRendezVous demande)
{
    return new DemandeModificationRendezVousResponseDto(
        demande.Id,
        demande.RendezVousId,
        demande.InitiateurId,
        demande.DestinataireId,
        demande.AncienneDisponibiliteId,
        demande.NouvelleDisponibiliteId,
        demande.AncienneDateHeureUtc,
        demande.AncienneDureeMinutes,
        demande.NouvelleDateHeureUtc,
        demande.NouvelleDureeMinutes,
        demande.CreeLeUtc,
        demande.ExpireLeUtc,
        demande.Statut.ToString(),
        demande.TraiteeLeUtc);
}

private IActionResult MapTraitementModificationResult(
    StatutTraitementModification resultat)
{
    if (resultat == StatutTraitementModification.Traitee)
    {
        return NoContent();
    }

    var (statusCode, code, message) = resultat switch
    {
        StatutTraitementModification.Introuvable =>
            (404, "modification_not_found",
                "La demande de modification est introuvable."),

        StatutTraitementModification.Interdit =>
            (403, "access_denied",
                "Vous ne pouvez pas répondre à cette demande."),

        StatutTraitementModification.DemandeurIntrouvable =>
            (403, "user_profile_not_found",
                "Profil utilisateur introuvable."),

        StatutTraitementModification.DejaTraitee =>
            (409, "modification_already_processed",
                "Cette demande a déjà été traitée."),

        StatutTraitementModification.Expiree =>
            (409, "modification_expired",
                "Cette demande de modification a expiré."),

        StatutTraitementModification.EtatInvalide =>
            (409, "invalid_appointment_state",
                "Le rendez-vous ne peut plus être modifié."),

        StatutTraitementModification.CreneauIndisponible =>
            (409, "slot_unavailable",
                "Les créneaux associés ne sont plus disponibles."),

        _ => throw new InvalidOperationException(
            "Résultat de traitement inattendu.")
    };

    return StatusCode(statusCode, new { code, message });
}

private IActionResult MapAnnulationResult(
    StatutAnnulationRendezVous resultat)
{
    if (resultat == StatutAnnulationRendezVous.Annule)
    {
        return NoContent();
    }

    var (statusCode, code, message) = resultat switch
    {
        StatutAnnulationRendezVous.Introuvable =>
            (404, "appointment_not_found",
                "Le rendez-vous est introuvable."),

        StatutAnnulationRendezVous.Interdit =>
            (403, "access_denied",
                "Vous ne pouvez pas annuler ce rendez-vous."),

        StatutAnnulationRendezVous.DemandeurIntrouvable =>
            (403, "user_profile_not_found",
                "Profil utilisateur introuvable."),

        StatutAnnulationRendezVous.EtatInvalide =>
            (409, "invalid_appointment_state",
                "Ce rendez-vous ne peut pas être annulé."),

        StatutAnnulationRendezVous.DelaiDepasse =>
            (409, "cancellation_deadline_exceeded",
                "La visite a déjà commencé."),

        StatutAnnulationRendezVous.CreneauIndisponible =>
            (409, "slot_unavailable",
                "Les créneaux associés ne peuvent pas être libérés."),

        StatutAnnulationRendezVous.MotifInvalide =>
            (400, "invalid_cancellation_reason",
                "Le motif ne peut pas dépasser 500 caractères."),

        _ => throw new InvalidOperationException(
            "Résultat d'annulation inattendu.")
    };

    return StatusCode(statusCode, new { code, message });
}
}