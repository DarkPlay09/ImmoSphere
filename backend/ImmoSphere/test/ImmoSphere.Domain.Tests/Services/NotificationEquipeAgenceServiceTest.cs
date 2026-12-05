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
    public async Task EmailShouldEncodeTheAgencyName()
    {
        var email = new FakeEmailService();
        var service = new NotificationEquipeAgenceService(email, NullLogger<NotificationEquipeAgenceService>.Instance);

        await service.NotifierRetraitAsync("claire@example.test", "Claire", "<b>Immo</b>");

        Assert.AreEqual("claire@example.test", email.Destinataire);
        Assert.Contains("&lt;b&gt;Immo&lt;/b&gt;", email.Contenu!);
    }

    [TestMethod]
    public async Task PromotionEmailShouldBeSentAndItsFailureNotPropagated()
    {
        var email = new FakeEmailService { Erreur = new InvalidOperationException() };
        var service = new NotificationEquipeAgenceService(email, NullLogger<NotificationEquipeAgenceService>.Instance);

        await service.NotifierPromotionGestionnaireAsync("claire@example.test", "Claire", "Immo Meuse");

        Assert.AreEqual("claire@example.test", email.Destinataire);
        Assert.Contains("gestionnaire", email.Contenu!);
    }

    private sealed class FakeEmailService : IEmailService
    {
        public Exception? Erreur { get; init; }
        public string? Destinataire { get; private set; }
        public string? Contenu { get; private set; }

        public Task SendEmailAsync(string to, string subject, string body)
        {
            Destinataire = to;
            Contenu = body;
            return Erreur is null ? Task.CompletedTask : Task.FromException(Erreur);
        }
    }
}
