namespace ImmoSphere.Domain.Services.Interfaces;

public enum LanguageUpdateResult
{
    Updated,
    InvalidLanguage,
    UserNotFound
}

public interface ILanguageService
{
    Task<LanguageUpdateResult> UpdateLanguageAsync(
        string userId, string? language, CancellationToken cancellationToken);
}
