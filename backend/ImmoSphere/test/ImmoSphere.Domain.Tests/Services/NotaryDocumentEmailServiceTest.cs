using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class NotaryDocumentEmailServiceTest
{
    private static readonly Guid CaseId = Guid.NewGuid();

    [TestMethod]
    public async Task SendsOnlySelectedDocumentsToSelectedParties()
    {
        var repository = new StubRepository();
        var email = new StubEmail();
        await Create(repository, email).SendAsync("notary", CaseId,
            ["peb", "plan", "peb"], ["client", "owner"], " Objet ", " Message ");

        Assert.AreEqual(1, email.Calls);
        CollectionAssert.AreEqual(new[] { "client@example.test", "owner@example.test" }, email.Recipients);
        CollectionAssert.AreEqual(new[] { "peb.pdf", "plan.pdf" }, email.Attachments.Select(a => a.Name).ToArray());
        CollectionAssert.AreEqual(new byte[] { 1, 2 }, email.Attachments[0].Content);
        Assert.AreEqual("application/pdf", email.Attachments[0].MimeType);
        Assert.AreEqual("Objet", email.Subject);
        Assert.AreEqual("Message", email.Body);
    }

    [TestMethod]
    public async Task NoDocumentsNoRecipientsAndMissingFieldsAreRejected()
    {
        var email = new StubEmail();
        var service = Create(new StubRepository(), email);
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.SendAsync("notary", CaseId, [], ["client"], "Objet", "Message"));
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.SendAsync("notary", CaseId, ["peb"], [], "Objet", "Message"));
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.SendAsync("notary", CaseId, ["peb"], ["client"], " ", "Message"));
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.SendAsync("notary", CaseId, ["peb"], ["client"], "Objet", " "));
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.SendAsync("notary", CaseId, ["peb"], ["client"], "Objet\r\nBcc: other@example.test", "Message"));
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.SendAsync("notary", CaseId, ["peb"], ["client"], new string('a', 201), "Message"));
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.SendAsync("notary", CaseId, ["peb"], ["client"], "Objet", new string('a', 10001)));
        Assert.AreEqual(0, email.Calls);
    }

    [TestMethod]
    public async Task RejectsArbitraryRecipientUnavailablePartyAndUnknownDocument()
    {
        var repository = new StubRepository();
        var email = new StubEmail();
        var service = Create(repository, email);
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.SendAsync("notary", CaseId, ["peb"], ["other@example.test"], "Objet", "Message"));
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.SendAsync("notary", CaseId, ["peb"], ["agency"], "Objet", "Message"));
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => service.SendAsync("notary", CaseId, ["peb", "other"], ["client"], "Objet", "Message"));
        Assert.AreEqual(0, email.Calls);
    }

    [TestMethod]
    public async Task RefusesUnverifiedNotaryAndInaccessibleCase()
    {
        var repository = new StubRepository();
        var email = new StubEmail();
        var service = Create(repository, email);
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.SendAsync("unverified", CaseId, ["peb"], ["client"], "Objet", "Message"));
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.SendAsync("", CaseId, ["peb"], ["client"], "Objet", "Message"));
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => service.SendAsync("other-notary", CaseId, ["peb"], ["client"], "Objet", "Message"));
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => service.SendAsync("notary", Guid.NewGuid(), ["peb"], ["client"], "Objet", "Message"));
        Assert.AreEqual(0, email.Calls);
    }

    [TestMethod]
    public async Task RefusesMissingOrOversizedAttachmentBeforeSending()
    {
        var repository = new StubRepository { MissingFile = true };
        var email = new StubEmail();
        var service = Create(repository, email);
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => service.SendAsync("notary", CaseId, ["peb"], ["client"], "Objet", "Message"));
        repository.MissingFile = false;
        repository.Content = new byte[6 * 1024 * 1024];
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.SendAsync("notary", CaseId, ["peb", "plan"], ["client"], "Objet", "Message"));
        Assert.AreEqual(0, email.Calls);
    }

    [TestMethod]
    public async Task SmtpFailureIsPropagated()
    {
        var email = new StubEmail { Failure = true };
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => Create(new StubRepository(), email)
            .SendAsync("notary", CaseId, ["peb"], ["client"], "Objet", "Message"));
        Assert.AreEqual(1, email.Calls);
    }

    private static NotaryDocumentEmailService Create(StubRepository repository, StubEmail email) =>
        new(new NotaryCaseService(repository), email);

    private sealed class StubRepository : INotaryCaseRepository
    {
        public bool MissingFile { get; set; }
        public byte[] Content { get; set; } = [1, 2];

        public Task<IReadOnlyList<NotaryCase>> GetCasesAsync(string identityUserId, string? clientId = null, Guid? caseId = null)
        {
            if (identityUserId == "unverified") throw new UnauthorizedAccessException();
            if (identityUserId != "notary" || caseId != CaseId)
                return Task.FromResult<IReadOnlyList<NotaryCase>>([]);
            var client = new NotaryCaseContact("client", "Test", "Client", null, "client@example.test", null);
            var owner = new NotaryCaseContact("owner", "Test", "Owner", null, "owner@example.test", null);
            var notary = new NotaryCaseContact("notary", "Test", "Notary", null, "notary@example.test", null);
            return Task.FromResult<IReadOnlyList<NotaryCase>>([
                new NotaryCase(CaseId, DateTime.UtcNow, client, owner, notary, null!, null,
                    [new("peb", "peb.pdf", "energy", "application/pdf", 2),
                     new("plan", "plan.pdf", "plan", "application/pdf", 2),
                     new("other-plan", "other-plan.pdf", "plan", "application/pdf", 2)])]);
        }

        public Task<int> CountPendingRequestsAsync(string identityUserId) => Task.FromResult(0);

        public Task<NotaryCaseFile> GetDocumentAsync(string identityUserId, Guid caseId, string documentId)
        {
            if (MissingFile) throw new KeyNotFoundException();
            return Task.FromResult(new NotaryCaseFile(documentId + ".pdf", Content));
        }
    }

    private sealed class StubEmail : IEmailWithAttachmentsService
    {
        public int Calls { get; private set; }
        public bool Failure { get; init; }
        public string[] Recipients { get; private set; } = [];
        public EmailAttachment[] Attachments { get; private set; } = [];
        public string? Subject { get; private set; }
        public string? Body { get; private set; }

        public Task SendEmailWithAttachmentsAsync(IReadOnlyList<string> recipients, string subject, string body,
            IReadOnlyList<EmailAttachment> attachments)
        {
            Calls++;
            Recipients = recipients.ToArray();
            Attachments = attachments.ToArray();
            Subject = subject;
            Body = body;
            return Failure ? Task.FromException(new InvalidOperationException("SMTP indisponible")) : Task.CompletedTask;
        }
    }
}
