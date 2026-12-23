using ImmoSphere.Domain.Exceptions.Auth;
using ImmoSphere.Domain.Exceptions.Profile;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Auth;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class AgentRequiredFieldsTest
{
    [TestMethod]
    [DataRow("   ", "Lambert", "a@test.be", "+32470112233", "BE0123456789", "IPI-501234", "AGENT_GIVEN_NAME_REQUIRED")]
    [DataRow("Noah", "  ", "a@test.be", "+32470112233", "BE0123456789", "IPI-501234", "AGENT_NAME_REQUIRED")]
    [DataRow("Noah", "Lambert", " ", "+32470112233", "BE0123456789", "IPI-501234", "AGENT_EMAIL_REQUIRED")]
    [DataRow("Noah", "Lambert", "not-an-email", "+32470112233", "BE0123456789", "IPI-501234", "AGENT_EMAIL_INVALID")]
    [DataRow("Noah", "Lambert", "a@test.be", "   ", "BE0123456789", "IPI-501234", "AGENT_PHONE_REQUIRED")]
    [DataRow("Noah", "Lambert", "a@test.be", "abc", "BE0123456789", "IPI-501234", "AGENT_PHONE_INVALID")]
    [DataRow("Noah", "Lambert", "a@test.be", "+32470112233", "BE0123456789", "   ", "AGENT_APPROVAL_NUMBER_REQUIRED")]
    public async Task RegisterAgentRejectsMissingOrInvalidRequiredFieldWithStableCode(
        string givenName,
        string name,
        string email,
        string phone,
        string enterpriseNumber,
        string approvalNumber,
        string expectedCode)
    {
        var repo = new FakeUserRepository("Agent immobilier");
        var service = CreateRegisterService(repo);

        var ex = await Assert.ThrowsExactlyAsync<RegisterException.InvalidFieldException>(() =>
            service.CreateUserAsync(
                name,
                givenName,
                email,
                "Password1",
                "agent",
                conditions: true,
                bceNumber: enterpriseNumber,
                phoneNumber: phone,
                approvalNumber: approvalNumber));

        Assert.AreEqual(expectedCode, ex.Code);
    }

    [TestMethod]
    public async Task RegisterAgentPersistsPhoneAndApprovalWithoutEnterpriseNumber()
    {
        var repo = new FakeUserRepository("Agent immobilier");
        var service = CreateRegisterService(repo);

        await service.CreateUserAsync(
            "Lambert",
            "Noah",
            "noah@test.be",
            "Password1",
            "agent",
            conditions: true,
            phoneNumber: "+32 470 11 22 33",
            approvalNumber: " IPI-501234 ");

        Assert.AreEqual("+32470112233", repo.SavedPhone);
        Assert.IsNull(repo.SavedEnterprise);
        Assert.AreEqual("IPI-501234", repo.SavedApproval);
    }

    [TestMethod]
    [DataRow("   ", "Lambert", "a@test.be", "+32470112233", "BE0123456789", "IPI-501234", "AGENT_GIVEN_NAME_REQUIRED")]
    [DataRow("Noah", "", "a@test.be", "+32470112233", "BE0123456789", "IPI-501234", "AGENT_NAME_REQUIRED")]
    [DataRow("Noah", "Lambert", "a@test.be", "   ", "BE0123456789", "IPI-501234", "AGENT_PHONE_REQUIRED")]
    [DataRow("Noah", "Lambert", "a@test.be", "+32470112233", "BE0123456789", "", "AGENT_APPROVAL_NUMBER_REQUIRED")]
    public async Task UpdateAgentProfileRefusesClearingAnyRequiredField(
        string givenName,
        string name,
        string email,
        string phone,
        string enterpriseNumber,
        string approvalNumber,
        string expectedCode)
    {
        var repo = new FakeUserRepository("Agent gestionnaire");
        var service = new UpdateProfileService(repo);

        var ex = await Assert.ThrowsExactlyAsync<InvalidInformationsExeption>(() =>
            service.UpdateProfileWithProfessionalFieldsAsync(
                "user-1",
                givenName,
                name,
                email,
                phone,
                enterpriseNumber,
                approvalNumber));

        Assert.AreEqual(expectedCode, ex.Code);
    }

    [TestMethod]
    public async Task UpdateAgentProfileAcceptsMissingEnterpriseNumber()
    {
        var repo = new FakeUserRepository("Agent immobilier");
        var service = new UpdateProfileService(repo);

        var result = await service.UpdateProfileWithProfessionalFieldsAsync(
            "user-1", "Noah", "Lambert", "noah@test.be", "+32470112233",
            enterpriseNumber: null, approvalNumber: "IPI-501234");

        Assert.IsNull(result.EnterpriseNumber);
        Assert.AreEqual("IPI-501234", repo.SavedApproval);
    }

    [TestMethod]
    public async Task UpdateClientProfileKeepsPhoneAndProfessionalNumbersOptional()
    {
        var repo = new FakeUserRepository("Client");
        var service = new UpdateProfileService(repo);

        var result = await service.UpdateProfileWithProfessionalFieldsAsync(
            "user-1",
            "Emma",
            "Dubois",
            "emma@test.be",
            phoneNumber: null,
            enterpriseNumber: null,
            approvalNumber: null);

        Assert.AreEqual("Emma", result.GivenName);
        Assert.IsNull(result.PhoneNumber);
    }

    private static RegisterService CreateRegisterService(FakeUserRepository repo) =>
        new(
            repo,
            new FakeEmailService(),
            new FakeEmailConfirmationService(),
            new FakeTokenService(),
            NullLogger<RegisterService>.Instance,
            new BceVerificationService(new FakeBceRepository()));

    private sealed class FakeUserRepository(string role) : IUserRepository
    {
        public string? SavedPhone { get; private set; }
        public string? SavedEnterprise { get; private set; }
        public string? SavedApproval { get; private set; }

        public bool UserExists(string email) => false;
        public Task<string?> FindUnconfirmedUserIdAsync(string email) => Task.FromResult<string?>(null);
        public Task<string> CreateUserAsync(string name, string givenName, string email, string password, string accountType, string? bceNumber = null, string language = "fr") =>
            Task.FromResult("user-1");
        public Task<bool> CheckPassFor(string login, string password) => Task.FromResult(true);
        public Task<(string Prenom, string Nom)?> GetProfileNameAsync(string identityUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult<(string, string)?>(("Noah", "Lambert"));
        public Task<(string Email, string? PhoneNumber, string? Role, bool IsVerified)?> GetAccountInfoAsync(string userId) =>
            Task.FromResult<(string, string?, string?, bool)?>(("noah@test.be", null, role, false));
        public Task<bool> IsEmailAvailableAsync(string userId, string email) => Task.FromResult(true);
        public Task<(string Id, string GivenName, string Name, string Email, string? PhoneNumber)> UpdateProfileAsync(
            string userId, string givenName, string name, string email, string? phoneNumber, string? emailChangeToken = null) =>
            Task.FromResult((userId, givenName, name, email, phoneNumber));

        public Task UpdateAgentProfessionalNumbersAsync(
            string identityUserId,
            string? phoneNumber,
            string? enterpriseNumber,
            string? approvalNumber,
            CancellationToken cancellationToken = default)
        {
            if (phoneNumber is not null) SavedPhone = phoneNumber;
            SavedEnterprise = enterpriseNumber;
            SavedApproval = approvalNumber;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeEmailService : IEmailService
    {
        public Task SendEmailAsync(string toEmail, string subject, string htmlBody) => Task.CompletedTask;
    }

    private sealed class FakeEmailConfirmationService : IEmailConfirmationService
    {
        public Task<string> GenerateCodeAsync(string userId) => Task.FromResult("123456");
        public Task<bool> VerifyCodeAsync(string email, string code) => Task.FromResult(true);
        public Task<string?> GenerateResendCodeAsync(string userId) => Task.FromResult<string?>("123456");
    }

    private sealed class FakeTokenService : ITokenService
    {
        public Task<string> GenerateTokenAsync(string email, bool rememberMe) => Task.FromResult("token");
    }

    private sealed class FakeBceRepository : IBceRepository
    {
        public Task<BceCompany?> GetCompanyAsync(string bceNumber) => Task.FromResult<BceCompany?>(null);
    }
}
