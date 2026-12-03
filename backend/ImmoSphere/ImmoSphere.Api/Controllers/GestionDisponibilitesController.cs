using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.RendezVous;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/biens/{bienId:int}/disponibilites/gestion")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class GestionDisponibilitesController(
    IGestionDisponibilitesService service)
    : ControllerBase
{
    [HttpGet]
    public Task<IActionResult> ConsulterAsync(
        int bienId,
        [FromQuery] DateOnly? dateDebut,
        [FromQuery] DateOnly? dateFin,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            if (dateDebut is null || dateFin is null)
            {
                return BadRequest(new
                {
                    code = "invalid_calendar_range",
                    message = "La période du calendrier est obligatoire."
                });
            }

            var resultat = await service.ConsulterAsync(
                identityUserId,
                bienId,
                dateDebut.Value,
                dateFin.Value,
                cancellationToken);

            return MapResultat(resultat);
        });
    }

    [HttpPost]
    public Task<IActionResult> AjouterAsync(
        int bienId,
        [FromBody] AjoutDisponibiliteRequestDto request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            if (request.Date is null
                || request.HeureDebut is null
                || request.HeureFin is null)
            {
                return BadRequest(new
                {
                    code = "required_fields",
                    message = "La date et les heures sont obligatoires."
                });
            }

            var resultat = await service.AjouterAsync(
                identityUserId,
                bienId,
                request.Date.Value,
                request.HeureDebut.Value,
                request.HeureFin.Value,
                cancellationToken);

            return MapResultat(resultat);
        });
    }
    
    [HttpPut("{creneauId:int}")]
    public Task<IActionResult> ModifierAsync(
        int bienId,
        int creneauId,
        [FromBody] AjoutDisponibiliteRequestDto request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            if (request.Date is null
                || request.HeureDebut is null
                || request.HeureFin is null)
            {
                return BadRequest(new
                {
                    code = "required_fields",
                    message = "La date et les heures sont obligatoires."
                });
            }

            var resultat = await service.ModifierAsync(
                identityUserId,
                bienId,
                creneauId,
                request.Date.Value,
                request.HeureDebut.Value,
                request.HeureFin.Value,
                cancellationToken);

            return MapResultat(resultat);
        });
    }
    
    [HttpDelete("{creneauId:int}")]
    public Task<IActionResult> SupprimerAsync(
        int bienId,
        int creneauId,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var resultat = await service.SupprimerAsync(
                identityUserId,
                bienId,
                creneauId,
                cancellationToken);

            return MapResultat(resultat);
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
        catch (ArgumentOutOfRangeException exception)
        {
            var (code, message) = exception.ParamName switch
            {
                "bienId" => (
                    "invalid_property_id",
                    "L'identifiant du bien est invalide."),

                "creneauId" => (
                    "invalid_slot_id",
                    "L'identifiant du créneau est invalide."),

                _ => (
                    "invalid_calendar_range",
                    "La période doit contenir entre 1 et 42 jours.")
            };

            return BadRequest(new
            {
                code,
                message
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }

    private IActionResult MapResultat(
        ResultatGestionDisponibilite resultat)
    {
        if (resultat.Statut
            == StatutGestionDisponibilite.Consulte
            && resultat.Calendrier is { } calendrier)
        {
            return Ok(new
            {
                calendrier.BienId,
                calendrier.Titre,
                calendrier.Prix,
                calendrier.Localite,
                calendrier.CodePostal,
                calendrier.Rue,
                calendrier.Numero,
                calendrier.ImagePrincipale,
                calendrier.TypeTransaction,
                calendrier.NombreChambres,
                calendrier.SurfaceHabitable,
                calendrier.Peb,
                calendrier.NomAnnonceur,
                calendrier.StatutPublication,
                calendrier.EtatCommercial,
                calendrier.PeutAjouter,
                calendrier.VisibleAuxClients,
                Creneaux = calendrier.Creneaux
                    .Select(ToCreneauDto)
                    .ToArray()
            });
        }

        if (resultat.Statut == StatutGestionDisponibilite.Cree
            && resultat.Creneau is { } creneau)
        {
            return StatusCode(201, ToCreneauDto(creneau));
        }
        
        if (resultat.Statut == StatutGestionDisponibilite.Modifie
            && resultat.Creneau is { } creneauModifie)
        {
            return Ok(ToCreneauDto(creneauModifie));
        }
        
        if (resultat.Statut == StatutGestionDisponibilite.Supprime)
        {
            return NoContent();
        }

        var (statusCode, code, message) =
            resultat.Statut switch
            {
                StatutGestionDisponibilite.BienIntrouvable =>
                    (404, "property_not_found",
                        "Le bien est introuvable."),

                StatutGestionDisponibilite.UtilisateurIntrouvable =>
                    (403, "user_profile_not_found",
                        "Profil utilisateur introuvable."),

                StatutGestionDisponibilite.Interdit =>
                    (403, "access_denied",
                        "Vous ne pouvez pas gérer ce bien."),

                StatutGestionDisponibilite.AnnonceNonEligible =>
                    (409, "listing_not_eligible",
                        "Cette annonce ne peut pas être gérée."),

                StatutGestionDisponibilite.BienIndisponible =>
                    (409, "property_unavailable",
                        "Ce bien n'est plus disponible à la visite."),

                StatutGestionDisponibilite.CreneauPasse =>
                    (400, "slot_in_past",
                        "Le créneau doit commencer dans le futur."),

                StatutGestionDisponibilite.PlageHoraireInvalide =>
                    (400, "invalid_time_range",
                        "L'heure de fin doit suivre l'heure de début."),

                StatutGestionDisponibilite.DureeInvalide =>
                    (400, "invalid_duration",
                        "La durée doit être comprise entre 15 et 120 minutes."),

                StatutGestionDisponibilite.PrecisionHoraireInvalide =>
                    (400, "invalid_time_precision",
                        "Les horaires doivent être précis à la minute."),

                StatutGestionDisponibilite.HoraireLocalInvalide =>
                    (400, "invalid_local_time",
                        "Cet horaire est invalide dans le fuseau belge."),

                StatutGestionDisponibilite.Chevauchement =>
                    (409, "slot_overlap",
                        "Ce créneau chevauche une disponibilité existante."),

                StatutGestionDisponibilite.EtatIncoherent =>
                    (409, "availability_state_conflict",
                        "Les disponibilités présentent une incohérence."),

                StatutGestionDisponibilite.CreneauIntrouvable =>
                    (404, "slot_not_found",
                        "Le créneau est introuvable."),

                StatutGestionDisponibilite.CreneauNonLibre =>
                    (409, "slot_not_available",
                        "Le créneau n'est plus libre."),

                _ => throw new InvalidOperationException(
                    "Résultat inattendu de gestion des disponibilités.")
            };

        return StatusCode(statusCode, new
        {
            code,
            message,
            creneauxEnConflit =
                resultat.CreneauxEnConflit ?? Array.Empty<int>()
        });
    }

    private static object ToCreneauDto(
        CreneauGestionResume creneau)
    {
        return new
        {
            creneau.Id,
            creneau.Date,
            creneau.HeureDebut,
            creneau.HeureFin,
            creneau.DureeMinutes,
            Etat = creneau.Etat.ToString(),
            creneau.PeutModifier,
            creneau.PeutSupprimer,
            creneau.RendezVousId,
            creneau.NomClient,
            creneau.TelephoneClient
        };
    }
}