using System.Text;
using System.Text.Json;
using ImmoSphere.Infrastructure.Services.Paiement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stripe;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/stripe/webhook")]
public sealed class StripeWebhookController(IConfiguration configuration, TraitementCheckout traitement) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(1048576)]
    public async Task<IActionResult> Recevoir(CancellationToken ct)
    {
        var secret = configuration["Paiement:Stripe:WebhookSecret"];
        if (!SecretConfigure(secret)) return StatusCode(503);
        var signature = Request.Headers["Stripe-Signature"].ToString();
        if (string.IsNullOrWhiteSpace(signature)) return BadRequest();

        NotificationStripe? notification;
        try
        {
            using var lecteur = new StreamReader(Request.Body, new UTF8Encoding(false, true),
                detectEncodingFromByteOrderMarks: false, leaveOpen: true);
            var contenu = await lecteur.ReadToEndAsync(ct);
            EventUtility.ValidateSignature(contenu, signature, secret!, 300);
            notification = Lire(contenu);
        }
        catch (Exception ex) when (ex is StripeException or JsonException or FormatException
            or DecoderFallbackException or InvalidOperationException or KeyNotFoundException or OverflowException)
        {
            return BadRequest();
        }

        if (notification is null) return Ok();
        return await traitement.TraiterAsync(notification, ct) switch
        {
            ResultatWebhook.Accepte => Ok(),
            ResultatWebhook.Incoherent => BadRequest(),
            _ => StatusCode(503)
        };
    }

    [NonAction]
    public static bool SecretConfigure(string? valeur) =>
        valeur is { Length: > 6 } && valeur.StartsWith("whsec_", StringComparison.Ordinal)
        && !valeur.Any(char.IsWhiteSpace);

    [NonAction]
    public static NotificationStripe? Lire(string contenu)
    {
        using var doc = JsonDocument.Parse(contenu);
        var evt = doc.RootElement;
        var type = evt.GetProperty("type").GetString();
        if (type is not ("checkout.session.completed" or "checkout.session.async_payment_succeeded"
            or "checkout.session.async_payment_failed" or "checkout.session.expired")) return null;

        var session = evt.GetProperty("data").GetProperty("object");
        var id = session.GetProperty("id").GetString();
        if (evt.GetProperty("livemode").ValueKind != JsonValueKind.False
            || session.GetProperty("livemode").ValueKind != JsonValueKind.False
            || id is null || !id.StartsWith("cs_test_", StringComparison.Ordinal)
            || session.GetProperty("object").GetString() != "checkout.session")
            throw new JsonException();

        if (!session.TryGetProperty("client_reference_id", out var reference)
            || !Guid.TryParseExact(reference.GetString(), "N", out var tentative)) return null;
        if (session.GetProperty("mode").GetString() != "payment"
            || session.GetProperty("currency").GetString() != "eur"
            || !session.GetProperty("amount_total").TryGetInt64(out var montant) || montant <= 0)
            throw new JsonException();

        var paiement = session.GetProperty("payment_status").GetString();
        var statut = session.GetProperty("status").GetString();
        IssueStripe? issue = (type, statut, paiement) switch
        {
            ("checkout.session.expired", "expired", "unpaid") => IssueStripe.Expire,
            ("checkout.session.async_payment_failed", "complete", "unpaid") => IssueStripe.Echec,
            ("checkout.session.completed", "complete", "unpaid") => null,
            ("checkout.session.completed" or "checkout.session.async_payment_succeeded", "complete", "paid")
                => IssueStripe.Paye,
            _ => throw new JsonException()
        };
        return issue.HasValue ? new(tentative, id, montant, issue.Value) : null;
    }
}
