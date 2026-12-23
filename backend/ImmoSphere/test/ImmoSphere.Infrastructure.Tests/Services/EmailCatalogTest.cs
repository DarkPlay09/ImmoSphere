using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Services.Email;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Services;

[TestClass]
public class EmailCatalogTest
{
    private static readonly DateTime Start = new(2026, 7, 6, 12, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    [DataRow("fr", "Bienvenue", "L’équipe ImmoSphere", "juillet")]
    [DataRow("nl", "Welkom", "Het ImmoSphere-team", "juli")]
    [DataRow("de", "Willkommen", "Ihr ImmoSphere-Team", "Juli")]
    [DataRow("en", "Welcome", "The ImmoSphere team", "July")]
    public void RendersAllTemplates(string language, string welcome, string signature, string month)
    {
        foreach (var type in Enum.GetValues<EmailType>())
        {
            var message = new EmailMessage(type)
            {
                FirstName = "Alice",
                Name = "Horizon",
                Reference = 123,
                Reason = "Exemple",
                Code = "012345",
                UntilUtc = Start,
                Visit = type >= EmailType.VisitProposed ? new VisitDetails(42, "Maison")
                {
                    StartUtc = Start,
                    ProposedUtc = Start.AddDays(1),
                    ExpiresUtc = Start.AddHours(-2),
                    Duration = 30,
                    ProposedDuration = 45,
                    ProposalCancelled = true
                } : null
            };

            var email = EmailCatalog.Render(message, language);
            Assert.AreEqual(language, email.Language);
            Assert.IsFalse(string.IsNullOrWhiteSpace(email.Subject), type.ToString());
            Assert.IsFalse(string.IsNullOrWhiteSpace(email.Html), type.ToString());
            Assert.IsFalse(email.Html.Contains('{'), type.ToString());
            var body = ImmoSphereEmailTemplate.CreateBody(email.Html, language);
            StringAssert.Contains(body.HtmlBody, $"lang=\"{language}\"");
            StringAssert.Contains(body.HtmlBody, signature);
            StringAssert.Contains(body.TextBody, signature);

            if (type == EmailType.Registration)
            {
                StringAssert.Contains(body.TextBody, welcome);
                StringAssert.Contains(body.TextBody, "012345");
            }

            if (type == EmailType.VisitProposed)
            {
                StringAssert.Contains(body.TextBody, month);
                StringAssert.Contains(body.TextBody, "14:00");
                StringAssert.Contains(body.TextBody, "45");
            }
        }
    }

    [TestMethod]
    public void EncodesUserTextOnlyOnceAndFallsBackToFrench()
    {
        var email = EmailCatalog.Render(new EmailMessage(EmailType.AgencyRejected)
        {
            FirstName = "<b>Alice</b>",
            Name = "Agence <Horizon>",
            Reason = "<script>{name}"
        }, "es");
        Assert.AreEqual("fr", email.Language);
        StringAssert.Contains(email.Html, "Bonjour &lt;b&gt;Alice&lt;/b&gt;");
        StringAssert.Contains(email.Html, "&lt;Horizon&gt;");
        StringAssert.Contains(email.Html, "&lt;script&gt;{name}");
    }

    [TestMethod]
    public void QueueUsesLanguageAtDeliveryAndPreservesLegacyNotifications()
    {
        var notification = AppointmentEmailQueue.Create(7, EmailType.VisitCancelled,
            new VisitDetails(42, "A & B") { StartUtc = Start, ProposalCancelled = true }, Start, "<test>");
        var german = AppointmentEmailQueue.Render(notification, "de");
        var dutch = AppointmentEmailQueue.Render(notification, "nl");
        Assert.AreEqual("Termin abgesagt", german.Subject);
        Assert.AreEqual("Afspraak geannuleerd", dutch.Subject);
        StringAssert.Contains(dutch.Html, "A &amp; B");
        StringAssert.Contains(dutch.Html, "&lt;test&gt;");
        StringAssert.Contains(dutch.Html, "wijzigingsvoorstel");

        var old = new NotificationRendezVousEntity { Sujet = "Ancien", Contenu = "<p>Message</p>" };
        Assert.AreEqual(new RenderedEmail(old.Sujet, old.Contenu, "fr"), AppointmentEmailQueue.Render(old, "de"));
    }

    [TestMethod]
    public async Task ResolvesAccountLanguageAndKeepsManualMessagesIntact()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new ApplicationDbContext(options);
        db.Utilisateurs.Add(new UtilisateurEntity
        {
            IdentityUserId = "42",
            IdentityUser = new ApplicationUser { Id = "42", Email = "a@example.org", NormalizedEmail = "A@EXAMPLE.ORG" },
            LanguePreferee = "nl"
        });
        await db.SaveChangesAsync();

        var transport = new FakeTransport();
        var service = new LocalizedEmailService(db, new UpperInvariantLookupNormalizer(), transport);
        await service.SendEmailAsync("A@example.org", new EmailMessage(EmailType.AdminGranted) { FirstName = "Eva" });
        Assert.AreEqual("nl", transport.Last!.Language);

        await service.SendEmailAsync("new@example.org", new EmailMessage(EmailType.EmailChange)
        {
            AccountId = "42", Code = "012345"
        });
        Assert.AreEqual("nl", transport.Last!.Language);

        await service.SendEmailAsync("a@example.org", new EmailMessage(EmailType.PasswordReset)
        {
            Language = "de-BE", Code = "012345"
        });
        Assert.AreEqual("de", transport.Last!.Language);

        await service.SendEmailWithAttachmentsAsync(["a@example.org", "external@example.org"], "Acte", "Texte libre", []);
        Assert.AreEqual("nl", transport.Documents["a@example.org"]);
        Assert.AreEqual("fr", transport.Documents["external@example.org"]);
    }

    private class FakeTransport : IEmailTransport
    {
        public RenderedEmail? Last { get; private set; }
        public Dictionary<string, string> Documents { get; } = [];

        public Task SendAsync(string to, RenderedEmail email)
        {
            Last = email;
            return Task.CompletedTask;
        }

        public Task SendWithAttachmentsAsync(IReadOnlyList<string> recipients, string subject, string body,
            IReadOnlyList<EmailAttachment> attachments, string language)
        {
            Assert.AreEqual("Acte", subject);
            Assert.AreEqual("Texte libre", body);
            foreach (var recipient in recipients) Documents.Add(recipient, language);
            return Task.CompletedTask;
        }
    }
}
