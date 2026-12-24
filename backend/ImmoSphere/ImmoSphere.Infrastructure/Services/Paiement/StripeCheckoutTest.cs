using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Infrastructure.Services.Paiement;

public sealed record SessionStripe(string Id, Uri Url);

public sealed class StripeCheckoutTest(HttpClient http, string? cle, string? origine)
{
    public static bool CleValide(string? valeur) =>
        valeur is { Length: > 8 } && valeur.StartsWith("sk_test_", StringComparison.Ordinal)
        && valeur[8..].All(char.IsAsciiLetterOrDigit);

    public Uri VerifierConfiguration()
    {
        if (!CleValide(cle))
            throw new InvalidOperationException("Stripe nécessite une clé secrète de test.");
        if (!Uri.TryCreate(origine, UriKind.Absolute, out var site)
            || (site.Scheme != "https" && !(site.Scheme == "http" && site.IsLoopback))
            || site.UserInfo != "" || site.PathAndQuery != "/" || site.Fragment != "")
            throw new InvalidOperationException("Origine du site invalide.");
        return site;
    }

    public async Task<bool> ExpirerAsync(Guid tentative, string session, CancellationToken ct)
    {
        VerifierConfiguration();
        if (!session.StartsWith("cs_test_", StringComparison.Ordinal)) return false;
        var chemin = "https://api.stripe.com/v1/checkout/sessions/" + Uri.EscapeDataString(session) + "/expire";
        using var request = new HttpRequestMessage(HttpMethod.Post, chemin);
        request.Headers.Authorization = new("Bearer", cle);
        request.Headers.Add("Idempotency-Key", $"expire-{tentative:N}");
        request.Content = new FormUrlEncodedContent(Array.Empty<KeyValuePair<string, string>>());
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest) return false;
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        return data.GetProperty("livemode").ValueKind == JsonValueKind.False
            && data.GetProperty("id").GetString() == session
            && data.GetProperty("client_reference_id").GetString() == tentative.ToString("N")
            && data.GetProperty("status").GetString() == "expired"
            && data.GetProperty("payment_status").GetString() == "unpaid";
    }

    public async Task<SessionStripe> CreerAsync(Guid tentative, FormuleAbonnement formule,
        bool agence, CancellationToken cancellationToken)
    {
        var site = VerifierConfiguration();
        if (tentative == Guid.Empty || (!RegleAbonnementAgence.EstFormuleProposee(formule.Nom)
            && !RegleAbonnementAgence.EstFormulePremium(formule.Nom))
            || formule.Prix is not decimal prix || prix <= 0 || prix > 999999.99m
            || decimal.Round(prix, 2) != prix)
            throw new ArgumentException("Tentative ou formule invalide.");

        var retour = new Uri(site, agence ? "/agency/subscription" : "/account/subscription");
        var reference = tentative.ToString("N");
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.stripe.com/v1/checkout/sessions");
        request.Headers.Authorization = new("Bearer", cle);
        request.Headers.Add("Idempotency-Key", reference);
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["mode"] = "payment",
            ["client_reference_id"] = reference,
            ["success_url"] = retour + "?stripe=retour&tentative=" + reference,
            ["cancel_url"] = retour + "?stripe=annule&tentative=" + reference,
            ["line_items[0][quantity]"] = "1",
            ["line_items[0][price_data][currency]"] = "eur",
            ["line_items[0][price_data][unit_amount]"] = (prix * 100).ToString("0", CultureInfo.InvariantCulture),
            ["line_items[0][price_data][product_data][name]"] = "ImmoSphere – " + formule.Nom
        });
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        if (data.GetProperty("livemode").ValueKind != JsonValueKind.False
            || data.GetProperty("id").GetString() is not string id
            || !id.StartsWith("cs_test_", StringComparison.Ordinal)
            || !Uri.TryCreate(data.GetProperty("url").GetString(), UriKind.Absolute, out var url)
            || url.Scheme != "https" || url.Host != "checkout.stripe.com" || !url.IsDefaultPort || url.UserInfo != "")
            throw new InvalidOperationException("Session de test Stripe invalide.");
        return new(id, url);
    }
}
