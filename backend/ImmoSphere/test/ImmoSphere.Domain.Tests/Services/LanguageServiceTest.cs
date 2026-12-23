using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public class LanguageServiceTest
{
    [TestMethod]
    [DataRow("fr", "fr")]
    [DataRow(" NL ", "nl")]
    [DataRow("DE", "de")]
    [DataRow("en", "en")]
    public async Task StoresNormalizedLanguageForCurrentUser(string input, string expected)
    {
        var repository = new FakeLanguageRepository();
        var result = await new LanguageService(repository).UpdateLanguageAsync("42", input, default);

        Assert.AreEqual(LanguageUpdateResult.Updated, result);
        Assert.AreEqual("42", repository.UserId);
        Assert.AreEqual(expected, repository.Language);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(" ")]
    [DataRow("es")]
    [DataRow("nl-BE")]
    [DataRow("fr,en")]
    public async Task RejectsInvalidPreferenceWithoutWriting(string? input)
    {
        var repository = new FakeLanguageRepository();
        var result = await new LanguageService(repository).UpdateLanguageAsync("42", input, default);

        Assert.AreEqual(LanguageUpdateResult.InvalidLanguage, result);
        Assert.IsNull(repository.UserId);
    }

    [TestMethod]
    public async Task ReportsMissingUser()
    {
        var service = new LanguageService(new FakeLanguageRepository());
        Assert.AreEqual(LanguageUpdateResult.UserNotFound,
            await service.UpdateLanguageAsync("unknown", "fr", default));
    }

    private class FakeLanguageRepository : ILanguageRepository
    {
        public string? UserId { get; private set; }
        public string? Language { get; private set; }

        public Task<bool> UpdateLanguageAsync(string userId, string language, CancellationToken cancellationToken)
        {
            UserId = userId;
            Language = language;
            return Task.FromResult(userId == "42");
        }
    }
}
