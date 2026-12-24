using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Infrastructure.Services.Paiement;

namespace ImmoSphere.Infrastructure.Tests;

[TestClass]
public sealed class StripeCheckoutTests
{
    [TestMethod]
    public async Task VerifierCheckout()
    {
        var handler = new FauxStripe();
        using var http = new HttpClient(handler);
        var id = Guid.NewGuid();
        var formule = new FormuleAbonnement(1, "Premium", 30, 10m);
        StripeCheckoutTest Client(string? cle) => new(http, cle, "https://example.org");
        foreach (var cle in new[] { null, "sk_live_exemple", "pk_test_exemple", "sk_test_" })
        {
            await Refus(() => Client(cle).CreerAsync(id, formule, false, default));
        }
        if (handler.Appels != 0) throw new Exception("Appel avec une clé interdite.");
        var client = Client("sk_test_exemple");
        foreach (var agence in new[] { false, true })
        {
            var tentative = Guid.NewGuid();
            var session = await client.CreerAsync(tentative, formule, agence, default);
            var chemin = agence ? "/agency/subscription" : "/account/subscription";
            if (session.Id != "cs_test_demo" || handler.Reference != tentative.ToString("N")
                || !handler.Corps.Contains("unit_amount]=1000&")
                || !handler.Corps.Contains(chemin + "?stripe=retour&tentative=" + tentative.ToString("N"))
                || !handler.Corps.Contains(chemin + "?stripe=annule&tentative=" + tentative.ToString("N"))
                || !handler.Corps.Contains("mode=payment&"))
                throw new Exception("Requête Stripe incorrecte.");
        }
        handler.Live = true;
        await Refus(() => client.CreerAsync(id, formule, false, default));
    }

    private static async Task Refus(Func<Task> action)
    {
        try { await action(); }
        catch (InvalidOperationException) { return; }
        throw new Exception("Le paiement aurait dû être refusé.");
    }

    private sealed class FauxStripe : HttpMessageHandler
    {
        public int Appels;
        public bool Live;
        public string Reference = "";
        public string Corps = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Appels++;
            Reference = request.Headers.GetValues("Idempotency-Key").Single();
            Corps = Uri.UnescapeDataString(await request.Content!.ReadAsStringAsync(token));
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = System.Net.Http.Json.JsonContent.Create(new
                {
                    livemode = Live, id = "cs_test_demo", url = "https://checkout.stripe.com/c/pay/demo"
                })
            };
        }
    }
}
