using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ImmoSphere.Api.Controllers;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Migrations;
using ImmoSphere.Infrastructure.Repositories;
using ImmoSphere.Infrastructure.Services.Paiement;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class StripeWebhookTests
{
    private const string Secret = "whsec_fictif_pour_tests";
    private static string Corps(Guid id, string type = "completed", string paiement = "paid",
        bool live = false, string devise = "eur", int total = 999) => JsonSerializer.Serialize(new
    {
        type = "checkout.session." + type, livemode = live,
        data = new { @object = new
        {
            @object = "checkout.session", livemode = live, id = "cs_test_" + id.ToString("N"),
            client_reference_id = id.ToString("N"), mode = "payment", currency = devise,
            amount_total = total, payment_status = paiement, status = type == "expired" ? "expired" : "complete"
        }}
    });

    private static Task<IActionResult> Envoyer(string corps, TraitementCheckout? service = null,
        string signature = Secret, int decalage = 0)
    {
        var config = new ConfigurationManager { ["Paiement:Stripe:WebhookSecret"] = Secret };
        var http = new DefaultHttpContext();
        http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(corps));
        long t = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + decalage;
        var mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(signature), Encoding.UTF8.GetBytes($"{t}.{corps}"));
        http.Request.Headers["Stripe-Signature"] = $"t={t},v1={Convert.ToHexStringLower(mac)}";
        var controller = new StripeWebhookController(config, service!)
            { ControllerContext = new ControllerContext { HttpContext = http } };
        return controller.Recevoir(default);
    }

    [TestMethod]
    public async Task RejetteSignatureInvalideAncienneModeReelEtAutreDevise()
    {
        var id = Guid.NewGuid();
        Assert.IsInstanceOfType<BadRequestResult>(await Envoyer(Corps(id), signature: "autre"));
        Assert.IsInstanceOfType<BadRequestResult>(await Envoyer(Corps(id), decalage: -600));
        Assert.IsInstanceOfType<BadRequestResult>(await Envoyer(Corps(id, live: true)));
        Assert.IsInstanceOfType<BadRequestResult>(await Envoyer(Corps(id, devise: "usd")));
    }

    [TestMethod]
    public async Task AttendConfirmationDesPaiementsDifferes()
    {
        var id = Guid.NewGuid();
        Assert.IsInstanceOfType<OkResult>(await Envoyer(Corps(id, paiement: "unpaid")));
        Assert.AreEqual(IssueStripe.Paye, StripeWebhookController.Lire(Corps(id, "async_payment_succeeded"))?.Issue);
        Assert.AreEqual(IssueStripe.Echec, StripeWebhookController.Lire(Corps(id, "async_payment_failed", "unpaid"))?.Issue);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task AppliqueChaquePeriodeUneSeuleFois(bool agence)
    {
        var connexion = Environment.GetEnvironmentVariable("IMMOSPHERE_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(connexion)) Assert.Inconclusive("PostgreSQL de test non configuré.");
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connexion).Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.ExecuteSqlRawAsync("""
            SET search_path TO pg_temp;
            CREATE TEMP TABLE utilisateur(id_utilisateur int PRIMARY KEY, nom text, identity_user_id text, id_agence int);
            CREATE TEMP TABLE agence(id_agence int PRIMARY KEY, nom text);
            CREATE TEMP TABLE "AspNetUserRoles" ("UserId" text, "RoleId" text);
            CREATE TEMP TABLE "AspNetRoles" ("Id" text, "Name" text);
            CREATE TEMP TABLE statut2(id_statut int PRIMARY KEY, libelle text);
            CREATE TEMP TABLE abonnement(id_abonnement int PRIMARY KEY, nom text, prix numeric, duree int);
            CREATE TEMP TABLE souscription(id_souscription serial PRIMARY KEY, date_debut date, date_fin date,
                id_utilisateur int, id_abonnement int, id_statut int);
            INSERT INTO agence VALUES (2,'Agence');
            INSERT INTO utilisateur VALUES (1,'Client','client',NULL),(2,'Manager','manager',2);
            INSERT INTO "AspNetRoles" VALUES ('r','Agent gestionnaire');
            INSERT INTO "AspNetUserRoles" VALUES ('manager','r');
            INSERT INTO statut2 VALUES (1,'Actif');
            INSERT INTO abonnement VALUES (1,'Plus',9.99,30);
            """);
        var sql = new AddCheckoutAttempts().UpOperations.OfType<SqlOperation>().Single().Sql;
        await db.Database.ExecuteSqlRawAsync(sql.Replace("CREATE TABLE", "CREATE TEMP TABLE"));
        var service = new TraitementCheckout(db, new AbonnementPersonnelRepository(db),
            new AbonnementAgenceRepository(db), new GestionAgenceRepository(db), TimeProvider.System,
            NullLogger<TraitementCheckout>.Instance);
        async Task<Guid> Creer(int? souscription = null, DateOnly? date = null)
        {
            var id = Guid.NewGuid();
            var session = "cs_test_" + id.ToString("N");
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO tentative_checkout(id,initiateur,agence,compte_id,formule_id,montant,duree,
                    souscription_id,date_fin_initiale,session_stripe)
                VALUES ({id},{(agence ? "manager" : "client")},{agence},{(agence ? 2 : 1)},1,9.99,30,
                    {souscription},{date},{session})
                """);
            return id;
        }

        using var http = new HttpClient(new ExpirationTest());
        var suivi = new SuiviCheckoutController(db, new StripeCheckoutTest(http, "sk_test_exemple", "https://example.org"),
            new AbonnementPersonnelRepository(db), new GestionAgenceRepository(db))
            { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        void Connecter(string sub) => suivi.HttpContext.User = new System.Security.Claims.ClaimsPrincipal(
            new System.Security.Claims.ClaimsIdentity([new System.Security.Claims.Claim("sub", sub)], "Test"));
        var abandon = await Creer();
        Connecter(agence ? "client" : "manager");
        Assert.IsInstanceOfType<NotFoundResult>(await suivi.Consulter(agence, abandon, default));
        Assert.IsInstanceOfType<NotFoundResult>(await suivi.Fermer(abandon, agence, default));
        Connecter(agence ? "manager" : "client");
        var attente = (OkObjectResult)await suivi.Consulter(agence, null, default);
        Assert.AreEqual(new SuiviCheckoutController.Statut(abandon, "attente", false, true), attente.Value);
        var ferme = (OkObjectResult)await suivi.Fermer(abandon, agence, default);
        Assert.AreEqual(new SuiviCheckoutController.Statut(abandon, "expire", false, false), ferme.Value);
        Assert.IsInstanceOfType<NoContentResult>(await suivi.Consulter(agence, null, default));

        var expire = await Creer();
        await Envoyer(Corps(expire,"expired","unpaid"), service);
        var echec = await Creer();
        await Envoyer(Corps(echec, "async_payment_failed", "unpaid"), service);
        var premier = await Creer();
        var autreSession = Corps(premier).Replace("cs_test_", "cs_test_autre_");
        Assert.IsInstanceOfType<BadRequestResult>(await Envoyer(autreSession, service));
        Assert.IsInstanceOfType<BadRequestResult>(await Envoyer(Corps(premier, total: 1), service));
        Assert.AreEqual(0, await db.Souscriptions.CountAsync());
        await db.Database.ExecuteSqlRawAsync("""
            ALTER TABLE tentative_checkout ADD CONSTRAINT panne CHECK (etat <> 'paye')
            """);
        await Assert.ThrowsExactlyAsync<Npgsql.PostgresException>(() => Envoyer(Corps(premier), service));
        db.ChangeTracker.Clear();
        Assert.AreEqual(0, await db.Souscriptions.CountAsync());
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE tentative_checkout DROP CONSTRAINT panne");
        for (int i = 0; i < 2; i++)
            Assert.IsInstanceOfType<OkResult>(await Envoyer(Corps(premier), service));
        var active = await db.Souscriptions.AsNoTracking().SingleAsync();
        var renouvellement = await Creer(active.Id, active.DateFin);
        for (int i = 0; i < 2; i++)
            Assert.IsInstanceOfType<OkResult>(await Envoyer(Corps(renouvellement), service));
        var paye = (OkObjectResult)await suivi.Fermer(renouvellement, agence, default);
        Assert.AreEqual(new SuiviCheckoutController.Statut(renouvellement, "paye", true, false), paye.Value);
        var resultat = await db.Souscriptions.AsNoTracking().SingleAsync();
        Assert.AreEqual(active.DateFin!.Value.AddMonths(1), resultat.DateFin);
    }

    private sealed class ExpirationTest : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.AreEqual(HttpMethod.Post, request.Method);
            var session = request.RequestUri!.Segments[^2].TrimEnd('/');
            Assert.AreEqual("expire", request.RequestUri.Segments.Last());
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = System.Net.Http.Json.JsonContent.Create(new {
                    id = session, client_reference_id = session["cs_test_".Length..],
                    livemode = false, status = "expired", payment_status = "unpaid"
                })
            });
        }
    }
}
