using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public class AgencyRequestServiceTest
{
    [TestMethod]
    public void ChecksBceAndNormalizesBelgianPrefix()
    {
        Assert.AreEqual("0999999922", AgencyRequest.NormalizeBce("BE 0999.999.922"));
        Assert.IsNull(AgencyRequest.NormalizeBce("0999999923"));
        Assert.IsNull(AgencyRequest.NormalizeBce("123"));
    }

    [TestMethod]
    public void ChecksFileSignatureExtensionAndSize()
    {
        var pdf = "%PDF-1.7\n%%EOF"u8.ToArray();
        Assert.AreEqual("application/pdf", AgencyProof.DetectType("preuve.PDF", pdf));
        Assert.IsNull(AgencyProof.DetectType("preuve.png", pdf));
        Assert.IsNull(AgencyProof.DetectType("preuve.exe", pdf));
        Assert.IsNull(AgencyProof.DetectType("preuve.pdf", "texte"u8));
        Assert.IsNull(AgencyProof.DetectType("preuve.pdf", new byte[AgencyProof.MaxSize + 1]));
    }

    [TestMethod]
    [DataRow(true, true)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    public async Task OnlyNewRequestsSendMailAndKeepTheirReference(bool created, bool available)
    {
        var repository = new Repository(new(Reference: 12, EmailSent: created ? false : null));
        var email = new Email(available);
        var service = new AgencyRequestService(repository, email, NullLogger<AgencyRequestService>.Instance);
        var request = new AgencyRequest("Agence", "0999999922", "Rue du Parc", "1", "4000", "Liège",
            "agence@example.org", "042223344", [new("preuve.pdf", "application/pdf", "%PDF-1.7\n%%EOF"u8.ToArray())]);

        var status = await service.SubmitAsync("agent", "agent@example.org", request, default);

        Assert.AreEqual(12, status.Reference);
        Assert.AreEqual(created ? "agent@example.org" : null, email.Recipient);
        Assert.AreEqual(created ? available : (bool?)null, status.EmailSent);
    }

    private sealed class Repository(AgencyRequestStatus result) : IAgencyRequestRepository
    {
        public Task<AgencyRequestStatus> GetStatusAsync(string userId, CancellationToken ct) =>
            Task.FromResult(result);

        public Task<AgencyRequestStatus> SubmitAsync(string userId, AgencyRequest request, CancellationToken ct) =>
            Task.FromResult(result);
    }

    private sealed class Email(bool available) : IEmailService
    {
        public string? Recipient { get; private set; }

        public Task SendEmailAsync(string to, string subject, string body)
        {
            Recipient = to;
            if (!available) throw new InvalidOperationException();
            return Task.CompletedTask;
        }
    }
}
