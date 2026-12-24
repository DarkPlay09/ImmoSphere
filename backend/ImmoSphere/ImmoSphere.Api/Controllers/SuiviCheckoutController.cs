using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Services.Paiement;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/stripe/tentatives")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SuiviCheckoutController(ApplicationDbContext db, StripeCheckoutTest stripe,
    IAbonnementPersonnelRepository particuliers, IGestionAgenceRepository gestion) : ControllerBase
{
    private sealed record Ligne(Guid Id, string Etat, string? Session, bool Renouvellement);
    public sealed record Statut(Guid Id, string Etat, bool Renouvellement, bool PeutFermer);

    [HttpGet]
    public async Task<IActionResult> Consulter([FromQuery] bool agence, [FromQuery] Guid? tentative, CancellationToken ct)
    {
        var ligne = await TrouverAsync(agence, tentative, ct);
        if (ligne is null) return tentative.HasValue ? NotFound() : NoContent();
        return Ok(Exposer(ligne));
    }

    [HttpPost("{tentative:guid}/fermer")]
    public async Task<IActionResult> Fermer(Guid tentative, [FromQuery] bool agence, CancellationToken ct)
    {
        var ligne = await TrouverAsync(agence, tentative, ct);
        if (ligne is null) return NotFound();
        if (ligne.Etat != "attente") return Ok(Exposer(ligne));
        if (ligne.Session is null) return Conflict();

        try
        {
            if (!await stripe.ExpirerAsync(tentative, ligne.Session, ct)) return Conflict();
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is HttpRequestException
            or InvalidOperationException or OperationCanceledException or KeyNotFoundException or System.Text.Json.JsonException)
        {
            return StatusCode(503);
        }

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE tentative_checkout SET etat = 'expire'
            WHERE id = {tentative} AND session_stripe = {ligne.Session} AND etat = 'attente'
            """, ct);
        var resultat = await TrouverAsync(agence, tentative, ct);
        return resultat is null ? NotFound() : Ok(Exposer(resultat));
    }

    private static Statut Exposer(Ligne ligne) =>
        new(ligne.Id, ligne.Etat, ligne.Renouvellement, ligne.Etat == "attente" && ligne.Session != null);

    private async Task<Ligne?> TrouverAsync(bool agence, Guid? tentative, CancellationToken ct)
    {
        var identite = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identite)) return null;
        int compte;
        if (agence)
        {
            var profil = await gestion.FindGestionnaireAsync(identite, ct);
            if (profil is not { EstGestionnaire: true, AgenceId: int id }) return null;
            compte = id;
        }
        else
        {
            var profil = await particuliers.FindCompteAsync(identite, ct);
            if (profil is null || profil.AgenceId != null) return null;
            compte = profil.UtilisateurId;
        }

        var requete = db.Database.SqlQuery<Ligne>($"""
            SELECT id AS "Id", etat AS "Etat", session_stripe AS "Session",
                   (souscription_id IS NOT NULL) AS "Renouvellement"
            FROM tentative_checkout
            WHERE agence = {agence} AND compte_id = {compte} AND initiateur = {identite}
            """);
        return tentative is Guid reference
            ? await requete.SingleOrDefaultAsync(t => t.Id == reference, ct)
            : await requete.SingleOrDefaultAsync(t => t.Etat == "attente", ct);
    }
}
