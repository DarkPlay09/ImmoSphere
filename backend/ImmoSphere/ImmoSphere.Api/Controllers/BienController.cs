using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using ImmoSphere.Api.Dtos.Biens;
using ImmoSphere.Infrastructure.Connectivity;
using ImmoSphere.Api.Errors;
using ImmoSphere.Api.Mappers;
using ImmoSphere.Api.Services;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/biens")]
public class BienController : ControllerBase
{
    private readonly IBienService _bienService;

    public BienController(IBienService bienService)
    {
        _bienService = bienService;
    }

    // ==========================================
    // CRÉATION D'UN BROUILLON
    // ==========================================

    [HttpPost]
    [Authorize(
        AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> CreateDraftAsync(
        [FromBody] CreationBrouillonBienRequestDto request,
        CancellationToken cancellationToken)
    {
        string? identityUserId = User.FindFirst(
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
            ResultatCreationBrouillonBien result =
                await _bienService.CreateDraftAsync(
                    identityUserId,
                    request.TypeBienId,
                    request.TypeTransactionId,
                    cancellationToken);

            return MapDraftCreationResult(result);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(new
            {
                code = "invalid_identifier",
                message = exception.Message
            });
        }
    }

    [HttpGet("favoris")]
    [Authorize(
        AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> GetMyFavoritesAsync(
        CancellationToken cancellationToken,
        [FromQuery] bool withoutActiveNotaryAssociation = false)
    {
        string? identityUserId = GetIdentityUserId();
        if (identityUserId is null)
        {
            return AuthenticationRequired();
        }

        try
        {
            IReadOnlyList<BienRechercheResume> favoris =
                await _bienService.GetMyFavoritesAsync(
                    identityUserId,
                    cancellationToken,
                    withoutActiveNotaryAssociation);

            return Ok(favoris
                .Select(BienResponseMapper.ToSearchItemResponseDto)
                .ToArray());
        }
        catch (UnauthorizedAccessException exception)
        {
            return StatusCode(403, new { message = exception.Message });
        }
    }

    [HttpGet("mes-brouillons")]
    [Authorize(
        AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> GetMyDraftsAsync(
        CancellationToken cancellationToken)
    {
        string? identityUserId = GetIdentityUserId();
        if (identityUserId is null)
        {
            return AuthenticationRequired();
        }

        IReadOnlyList<BrouillonBienResume> drafts =
            await _bienService.GetMyDraftsAsync(
                identityUserId,
                cancellationToken);

        return Ok(drafts.Select(d => new BrouillonBienResumeDto(
            d.Id,
            d.Titre,
            d.TypeBienId,
            d.TypeBien,
            d.TypeTransactionId,
            d.TypeTransaction,
            d.Prix,
            d.Localite,
            d.ImagePrincipale)));
    }

    [HttpGet("{id:int}/brouillon")]
    [Authorize(
        AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> GetDraftAsync(
        int id,
        CancellationToken cancellationToken)
    {
        string? identityUserId = GetIdentityUserId();
        if (identityUserId is null)
        {
            return AuthenticationRequired();
        }

        try
        {
            BrouillonBienDetail? draft = await _bienService.GetDraftAsync(
                identityUserId,
                id,
                cancellationToken);

            return draft is null
                ? DraftNotFound()
                : Ok(ToDraftDetailDto(draft));
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return InvalidDraftRequest(exception);
        }
    }

    [HttpGet("{id:int}/brouillon/completude")]
    [Authorize(
        AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> GetDraftCompletenessAsync(
        int id,
        CancellationToken cancellationToken)
    {
        string? identityUserId = GetIdentityUserId();
        if (identityUserId is null)
        {
            return AuthenticationRequired();
        }

        try
        {
            ResultatCompletudeBrouillon? result =
                await _bienService.GetDraftCompletenessAsync(
                    identityUserId,
                    id,
                    cancellationToken);

            return result is null
                ? DraftNotFound()
                : Ok(new CompletudeBrouillonResponseDto(
                    result.EstComplet,
                    result.ChampsManquants));
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return InvalidDraftRequest(exception);
        }
    }

    [HttpPost("{id:int:min(1)}/brouillon/couverture-internet/verifier")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> VerifierCouvertureInternetAsync(
        int id,
        [FromServices] VerificationCouvertureInternet verification,
        [FromServices] IBienCouvertureInternetRepository couverturesInternet,
        CancellationToken cancellationToken)
    {
        string? identityUserId = GetIdentityUserId();
        if (identityUserId is null)
        {
            return AuthenticationRequired();
        }

        BrouillonBienDetail? brouillon = await _bienService.GetDraftAsync(identityUserId, id, cancellationToken);
        if (brouillon is not { StatutPublication: StatutAnnonce.Brouillon })
        {
            return DraftNotFound();
        }

        try
        {
            DateTimeOffset verifieLeUtc = DateTimeOffset.UtcNow;
            IReadOnlyList<FixedInternetCoverage>? couverture = await verification.VerifierAsync(
                brouillon.Rue, brouillon.Numero, brouillon.CodePostal, brouillon.Boite,
                brouillon.AdresseLatitude, brouillon.AdresseLongitude, cancellationToken);
            if (couverture is null)
            {
                return UnprocessableEntity(new
                {
                    code = "address_not_geocoded",
                    message = "L’adresse du brouillon n’a pas pu être localisée précisément."
                });
            }

            if (!await couverturesInternet.EnregistrerAsync(
                    identityUserId, brouillon, couverture, verifieLeUtc, cancellationToken))
            {
                return Conflict(new
                {
                    code = "internet_coverage_outdated",
                    message = "Le brouillon a changé ou un contrôle plus récent a été enregistré."
                });
            }

            return Ok(new CouvertureInternetBrouillonResponseDto(couverture.Select(reseau =>
                new ReseauInternetResponseDto(reseau.NetworkOperator, reseau.Network,
                    reseau.Technology, reseau.DownloadRange, reseau.UploadRange)).ToArray()));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return StatusCode(504, new
            {
                code = "internet_coverage_timeout",
                message = "La vérification de la couverture Internet a pris trop de temps."
            });
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            return StatusCode(502, new
            {
                code = "internet_coverage_unavailable",
                message = "Le service de vérification de la couverture Internet est indisponible."
            });
        }
    }

    [HttpPost("{id:int}/publier")]
    [Authorize(
        AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> PublishAsync(
        int id,
        [FromServices] VerificationCouvertureApresPublication verificationCouverture,
        CancellationToken cancellationToken)
    {
        string? identityUserId = GetIdentityUserId();
        if (identityUserId is null)
        {
            return AuthenticationRequired();
        }

        try
        {
            ResultatPublicationAnnonce result = await _bienService.PublishAsync(
                identityUserId,
                id,
                cancellationToken);

            if (result.Statut == StatutPublicationAnnonce.Publiee)
            {
                verificationCouverture.Planifier(id);
            }

            return result.Statut switch
            {
                StatutPublicationAnnonce.Publiee => Ok(new
                {
                    statutPublication = nameof(StatutAnnonce.Publiee)
                }),
                StatutPublicationAnnonce.Introuvable => DraftNotFound(),
                StatutPublicationAnnonce.Interdit => PropertyNotOwned(),
                StatutPublicationAnnonce.Incomplete => Conflict(new
                {
                    code = "incomplete_advertisement",
                    message = "L’annonce est incomplète.",
                    champsManquants = result.ChampsManquants ?? []
                }),
                StatutPublicationAnnonce.RetireeParModeration =>
                    StatusCode(StatusCodes.Status403Forbidden, new
                    {
                        code = "removed_by_moderation",
                        message = "Cette annonce ne peut pas être republiée."
                    }),
                StatutPublicationAnnonce.EtatInvalide => Conflict(new
                {
                    code = "invalid_advertisement_state",
                    message = "L’annonce ne peut pas être publiée dans cet état."
                }),
                // Même code que le quota de création : le front affiche la limite et le nombre actuel.
                StatutPublicationAnnonce.QuotaAtteint => Conflict(new
                {
                    code = "advertisement_quota_reached",
                    limite = result.Limite,
                    actuel = result.NombreActuel
                }),
                _ => throw new InvalidOperationException(
                    "Résultat de publication inattendu.")
            };
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return InvalidDraftRequest(exception);
        }
    }

    [HttpPost("{id:int}/retirer")]
    [Authorize(
        AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> WithdrawAsync(
        int id,
        CancellationToken cancellationToken)
    {
        string? identityUserId = GetIdentityUserId();
        if (identityUserId is null)
        {
            return AuthenticationRequired();
        }

        try
        {
            StatutRetraitAnnonce result = await _bienService.WithdrawAsync(
                identityUserId,
                id,
                cancellationToken);

            return result switch
            {
                StatutRetraitAnnonce.Retiree => NoContent(),
                StatutRetraitAnnonce.Introuvable => DraftNotFound(),
                StatutRetraitAnnonce.Interdit => PropertyNotOwned(),
                StatutRetraitAnnonce.EtatInvalide => Conflict(new
                {
                    code = "invalid_advertisement_state",
                    message = "Seule une annonce publiée peut être retirée."
                }),
                _ => throw new InvalidOperationException(
                    "Résultat de retrait inattendu.")
            };
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return InvalidDraftRequest(exception);
        }
    }

    [HttpPut("{id:int}/brouillon")]
    [Authorize(
        AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> UpdateDraftAsync(
        int id,
        [FromBody] ModificationBrouillonBienRequestDto request,
        [FromServices] VerificationCouvertureApresPublication verificationCouverture,
        CancellationToken cancellationToken)
    {
        string? identityUserId = GetIdentityUserId();
        if (identityUserId is null)
        {
            return AuthenticationRequired();
        }

        try
        {
            StatutModificationBrouillonBien result =
                await _bienService.UpdateDraftAsync(
                    identityUserId,
                    id,
                    ToDraftModification(request),
                    cancellationToken);

            if (result == StatutModificationBrouillonBien.AdressePublieeModifiee)
                verificationCouverture.Planifier(id);

            return MapDraftUpdateResult(result);
        }
        catch (ArgumentException exception)
        {
            return InvalidDraftRequest(exception);
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public Task<IActionResult> DeleteListingAsync(int id, CancellationToken cancellationToken) =>
        DeleteAsync(id, draftOnly: false, cancellationToken);

    [HttpDelete("{id:int}/brouillon")]
    [Authorize(
        AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public Task<IActionResult> DeleteDraftAsync(int id, CancellationToken cancellationToken) =>
        DeleteAsync(id, draftOnly: true, cancellationToken);

    private async Task<IActionResult> DeleteAsync(
        int id,
        bool draftOnly,
        CancellationToken cancellationToken)
    {
        string? identityUserId = GetIdentityUserId();
        if (identityUserId is null)
        {
            return AuthenticationRequired();
        }

        try
        {
            bool deleted = draftOnly
                ? await _bienService.DeleteDraftAsync(identityUserId, id, cancellationToken)
                : await _bienService.DeleteListingAsync(identityUserId, id, cancellationToken);

            return deleted ? NoContent() : DraftNotFound();
        }
        catch (BienAvecVenteException exception)
        {
            return Conflict(new { code = "bien_avec_vente", message = exception.Message });
        }
        catch (BienNonPossedeException)
        {
            return PropertyNotOwned();
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return InvalidDraftRequest(exception);
        }
    }
    
    
    // ==========================================
    // RECHERCHE DES BIENS
    // ==========================================

    [HttpGet]
    public async Task<ActionResult<RechercheBiensResponseDto>> SearchAsync(
        [FromQuery] RechercheBiensQueryDto request,
        CancellationToken cancellationToken)
    {
        var criteres = new CriteresRechercheBiens
        {
            Recherche = request.Recherche,
            Localite = request.Localite,
            CodePostal = request.CodePostal,

            ProvinceId = request.ProvinceId,
            TypeTransactionId = request.TypeTransactionId,
            TypeBienId = request.TypeBienId,
            PebBienId = request.PebBienId,
            EtatId = request.EtatId,

            PrixMin = request.PrixMin,
            PrixMax = request.PrixMax,

            SurfaceMin = request.SurfaceMin,
            SurfaceMax = request.SurfaceMax,

            DebitInternetMinMbps = request.DebitInternetMinMbps,

            NbChambresMin = request.NbChambresMin,
            NbSdbMin = request.NbSdbMin,

            Garage = request.Garage,
            Parking = request.Parking,
            Jardin = request.Jardin,
            Terrasse = request.Terrasse,
            Balcon = request.Balcon,
            Ascenseur = request.Ascenseur,
            Piscine = request.Piscine,

            Tri = request.Tri,
            Page = request.Page,
            TaillePage = request.TaillePage
        };
        
        // Recherche dans PostgreSQL.
        ResultatRechercheBiens resultat = await _bienService.SearchAsync(criteres, cancellationToken);
        
        // Conversion vers le DTO HTTP.
        RechercheBiensResponseDto response = BienResponseMapper.ToSearchResponseDto(resultat);
        
        return Ok(response);
    }
    
    
    // ==========================================
    // DÉTAIL D'UN BIEN
    // ==========================================
    
    [HttpGet("{id:int}/similaires")]
    public Task<ActionResult<IReadOnlyList<BienRechercheItemResponseDto>>> GetSimilarAsync(
        int id, CancellationToken cancellationToken, [FromQuery] int? page = null) =>
        GetRecommendationsAsync(id, cancellationToken, sameTransactionOnly: false, page);

    [HttpGet("{id:int}/autres-biens")]
    public Task<ActionResult<IReadOnlyList<BienRechercheItemResponseDto>>> GetOtherPropertiesAsync(
        int id, CancellationToken cancellationToken, [FromQuery] int? page = null) =>
        GetRecommendationsAsync(id, cancellationToken, sameTransactionOnly: true, page);

    private async Task<ActionResult<IReadOnlyList<BienRechercheItemResponseDto>>> GetRecommendationsAsync(
        int id, CancellationToken cancellationToken, bool sameTransactionOnly, int? page)
    {
        try
        {
            const int pageSize = 4;
            var biens = await _bienService.GetSimilarAsync(id, cancellationToken, sameTransactionOnly, page);
            var items = biens.Take(pageSize).Select(BienResponseMapper.ToSearchItemResponseDto).ToArray();
            return page.HasValue ? Ok(new { biens = items, aUnePageSuivante = biens.Count > pageSize }) : Ok(items);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BienDetailResponseDto>> GetPublishedBienByIdAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            Bien bien = await _bienService.GetPublishedBienByIdAsync(
                id,
                cancellationToken
            );

            BienDetailResponseDto response =
                BienResponseMapper.ToDetailResponseDto(bien);

            return Ok(response);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    private IActionResult MapDraftCreationResult(
        ResultatCreationBrouillonBien result)
    {
        return result.Statut switch
        {
            StatutCreationBrouillonBien.Cree
                when result.BienId is int id =>
                StatusCode(
                    StatusCodes.Status201Created,
                    new CreationBrouillonBienResponseDto(
                        id,
                        nameof(StatutAnnonce.Brouillon))),

            StatutCreationBrouillonBien.QuotaAtteint =>
                Conflict(new
                {
                    code = "advertisement_quota_reached",
                    message = "La limite d’annonces actives est atteinte.",
                    limite = result.Limite,
                    actuel = result.NombreActuel
                }),

            StatutCreationBrouillonBien.UtilisateurIntrouvable =>
                StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        code = "user_profile_not_found",
                        message = "Profil utilisateur introuvable."
                    }),

            StatutCreationBrouillonBien.TypeBienIntrouvable =>
                NotFound(new
                {
                    code = "property_type_not_found",
                    message = "Le type de bien est introuvable."
                }),

            StatutCreationBrouillonBien.TypeTransactionIntrouvable =>
                NotFound(new
                {
                    code = "transaction_type_not_found",
                    message = "Le type de transaction est introuvable."
                }),

            _ => throw new InvalidOperationException(
                "Résultat de création inattendu.")
        };
    }

    private string? GetIdentityUserId()
    {
        string? identityUserId = User.FindFirst(
            JwtRegisteredClaimNames.Sub)?.Value;

        return string.IsNullOrWhiteSpace(identityUserId)
            ? null
            : identityUserId;
    }

    private IActionResult AuthenticationRequired()
    {
        return Unauthorized(new
        {
            code = "authentication_required",
            message = "Session invalide."
        });
    }

    private IActionResult DraftNotFound()
    {
        return NotFound(new
        {
            code = "draft_not_found",
            message = "Le brouillon est introuvable."
        });
    }

    private IActionResult PropertyNotOwned()
    {
        return StatusCode(StatusCodes.Status403Forbidden, new
        {
            code = ApiErrorCodes.PropertyNotOwned,
            message = "Vous n'êtes pas autorisé à agir sur cette annonce."
        });
    }

    private IActionResult InvalidDraftRequest(Exception exception)
    {
        return BadRequest(new
        {
            code = "invalid_draft_data",
            message = exception.Message
        });
    }

    private IActionResult MapDraftUpdateResult(
        StatutModificationBrouillonBien result)
    {
        return result switch
        {
            StatutModificationBrouillonBien.Modifie or StatutModificationBrouillonBien.AdressePublieeModifiee => NoContent(),
            StatutModificationBrouillonBien.Introuvable => DraftNotFound(),
            StatutModificationBrouillonBien.Interdit => PropertyNotOwned(),
            StatutModificationBrouillonBien.BienVendu => Conflict(new ApiError(
                ApiErrorCodes.BienSoldNotEditable,
                "Un bien vendu ne peut pas être modifié.")),
            StatutModificationBrouillonBien.TypeBienIntrouvable =>
                ReferenceNotFound("property_type_not_found", "type de bien"),
            StatutModificationBrouillonBien.TypeTransactionIntrouvable =>
                ReferenceNotFound(
                    "transaction_type_not_found",
                    "type de transaction"),
            StatutModificationBrouillonBien.PebIntrouvable =>
                ReferenceNotFound("peb_not_found", "PEB"),
            StatutModificationBrouillonBien.EtatIntrouvable =>
                ReferenceNotFound("property_state_not_found", "état"),
            StatutModificationBrouillonBien.EtatVenteIntrouvable =>
                ReferenceNotFound("sale_state_not_found", "état de vente"),
            StatutModificationBrouillonBien.TypeConfigurationIntrouvable =>
                ReferenceNotFound(
                    "configuration_type_not_found",
                    "type de configuration"),
            StatutModificationBrouillonBien.ProvinceIntrouvable =>
                ReferenceNotFound("province_not_found", "province"),
            StatutModificationBrouillonBien.TypeChauffageIntrouvable =>
                ReferenceNotFound(
                    "heating_type_not_found",
                    "type de chauffage"),
            _ => throw new InvalidOperationException(
                "Résultat de modification inattendu.")
        };
    }

    private IActionResult ReferenceNotFound(string code, string reference)
    {
        return NotFound(new
        {
            code,
            message = $"Le {reference} est introuvable."
        });
    }

    private static BrouillonBienDetailResponseDto ToDraftDetailDto(
        BrouillonBienDetail draft)
    {
        return new BrouillonBienDetailResponseDto
        {
            Id = draft.Id,
            StatutPublication = draft.StatutPublication.ToString(),
            Titre = draft.Titre,
            Description = draft.Description,
            Rue = draft.Rue,
            Numero = draft.Numero,
            Boite = draft.Boite,
            CodePostal = draft.CodePostal,
            Localite = draft.Localite,
            Region = ReferentielCommunes.TrouverRegion(null, draft.Localite, draft.CodePostal),
            IdentifiantAdresseBest = draft.IdentifiantAdresseBest,
            AnneeConstruction = draft.AnneeConstruction,
            ConsommationEnergie = draft.ConsommationEnergie,
            NumeroPeb = draft.NumeroPeb,
            CheminPeb = draft.CheminPeb,
            Prix = draft.Prix,
            Etage = draft.Etage,
            SurfaceHabitable = draft.SurfaceHabitable,
            SurfaceJardin = draft.SurfaceJardin,
            SurfaceTerrain = draft.SurfaceTerrain,
            SurfaceTerrasse = draft.SurfaceTerrasse,
            NombreChambres = draft.NombreChambres,
            NombreSallesDeBain = draft.NombreSallesDeBain,
            NombreToilettes = draft.NombreToilettes,
            NombreEtages = draft.NombreEtages,
            Garage = draft.Garage,
            Parking = draft.Parking,
            Jardin = draft.Jardin,
            Terrasse = draft.Terrasse,
            Balcon = draft.Balcon,
            Cave = draft.Cave,
            Grenier = draft.Grenier,
            Ascenseur = draft.Ascenseur,
            Piscine = draft.Piscine,
            Cheminee = draft.Cheminee,
            AdresseConfidentielle = draft.AdresseConfidentielle,
            TypeBienId = draft.TypeBienId,
            TypeTransactionId = draft.TypeTransactionId,
            PebBienId = draft.PebBienId,
            EtatId = draft.EtatId,
            EtatVenteId = draft.EtatVenteId,
            TypeConfigurationId = draft.TypeConfigurationId,
            ProvinceId = draft.ProvinceId,
            TypeChauffageId = draft.TypeChauffageId,
            AnnonceurNom = draft.AnnonceurNom,
            AnnonceurEmail = draft.AnnonceurEmail,
            AnnonceurTelephone = draft.AnnonceurTelephone,
            EstProprietaire = draft.EstProprietaire
        };
    }

    private static ModificationBrouillonBien ToDraftModification(
        ModificationBrouillonBienRequestDto request)
    {
        return new ModificationBrouillonBien
        {
            Titre = request.Titre,
            Description = request.Description,
            Rue = request.Rue,
            Numero = request.Numero,
            Boite = request.Boite,
            CodePostal = request.CodePostal,
            Localite = request.Localite,
            AnneeConstruction = request.AnneeConstruction,
            ConsommationEnergie = request.ConsommationEnergie,
            NumeroPeb = request.NumeroPeb,
            Prix = request.Prix,
            Etage = request.Etage,
            SurfaceHabitable = request.SurfaceHabitable,
            SurfaceJardin = request.SurfaceJardin,
            SurfaceTerrain = request.SurfaceTerrain,
            SurfaceTerrasse = request.SurfaceTerrasse,
            NombreChambres = request.NombreChambres,
            NombreSallesDeBain = request.NombreSallesDeBain,
            NombreToilettes = request.NombreToilettes,
            NombreEtages = request.NombreEtages,
            Garage = request.Garage,
            Parking = request.Parking,
            Jardin = request.Jardin,
            Terrasse = request.Terrasse,
            Balcon = request.Balcon,
            Cave = request.Cave,
            Grenier = request.Grenier,
            Ascenseur = request.Ascenseur,
            Piscine = request.Piscine,
            Cheminee = request.Cheminee,
            AdresseConfidentielle = request.AdresseConfidentielle,
            TypeBienId = request.TypeBienId,
            TypeTransactionId = request.TypeTransactionId,
            PebBienId = request.PebBienId,
            EtatId = request.EtatId,
            EtatVenteId = request.EtatVenteId,
            TypeConfigurationId = request.TypeConfigurationId,
            ProvinceId = request.ProvinceId,
            TypeChauffageId = request.TypeChauffageId
        };
    }
}
