using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class NotificationEquipeAgenceServiceTest
{
    [TestMethod]
    public async Task SendingFailureShouldNotBePropagated()
    {
        var service = new NotificationEquipeAgenceService(
            new FakeEmailService { Erreur = new InvalidOperationException() },
            NullLogger<NotificationEquipeAgenceService>.Instance);

        await service.NotifierRattachementAsync("antoine@example.test", "Antoine", "Immo Meuse");
    }

    [TestMethod]
    public async Task EmailShouldForwardTheAgencyName()
    {
        var email = new FakeEmailService();
        var service = new NotificationEquipeAgenceService(email, NullLogger<NotificationEquipeAgenceService>.Instance);

        await service.NotifierRetraitAsync("claire@example.test", "Claire", "<b>Immo</b>");

        Assert.AreEqual("claire@example.test", email.Destinataire);
        Assert.AreEqual(EmailType.AgencyLeft, email.Message!.Type);
        Assert.AreEqual("<b>Immo</b>", email.Message.Name);
    }

    [TestMethod]
    public async Task PromotionEmailShouldBeSentAndItsFailureNotPropagated()
    {
        var email = new FakeEmailService { Erreur = new InvalidOperationException() };
        var service = new NotificationEquipeAgenceService(email, NullLogger<NotificationEquipeAgenceService>.Instance);

        await service.NotifierPromotionGestionnaireAsync("claire@example.test", "Claire", "Immo Meuse");

        Assert.AreEqual("claire@example.test", email.Destinataire);
        Assert.AreEqual(EmailType.AgencyManager, email.Message!.Type);
    }

    private sealed class FakeEmailService : IEmailService
    {
        public Exception? Erreur { get; init; }
        public string? Destinataire { get; private set; }
        public EmailMessage? Message { get; private set; }

        public Task SendEmailAsync(string to, EmailMessage message)
        {
            Destinataire = to;
            Message = message;
            return Erreur is null ? Task.CompletedTask : Task.FromException(Erreur);
        }
    }
}
