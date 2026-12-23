namespace ImmoSphere.Domain.Repository;

public interface ILanguageRepository
{
    Task<bool> UpdateLanguageAsync(string userId, string language, CancellationToken cancellationToken);
}
