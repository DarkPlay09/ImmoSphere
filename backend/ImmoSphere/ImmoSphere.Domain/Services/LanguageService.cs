using ImmoSphere.Domain.Core;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public class LanguageService(ILanguageRepository repository) : ILanguageService
{
    public async Task<LanguageUpdateResult> UpdateLanguageAsync(
        string userId, string? language, CancellationToken cancellationToken)
    {
        var code = SupportedLanguages.NormalizePreference(language);
        if (code == null) return LanguageUpdateResult.InvalidLanguage;

        return await repository.UpdateLanguageAsync(userId, code, cancellationToken)
            ? LanguageUpdateResult.Updated
            : LanguageUpdateResult.UserNotFound;
    }
}
