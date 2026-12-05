using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public class NotaryProfileService : INotaryProfileService
{
    private readonly INotaryProfileRepository _repository;

    public NotaryProfileService(INotaryProfileRepository repository)
    {
        _repository = repository;
    }

    public Task<NotaryProfileState?> GetAsync(string userId) => _repository.GetAsync(userId);
    public Task<IReadOnlyList<NotaryProvince>> GetProvincesAsync() => _repository.GetProvincesAsync();

    public Task<NotaryProfileState> SaveAsync(string userId, NotaryProfile profile)
    {
        if (profile.ProvinceId <= 0 || !Valid(profile.Street, 150) || !Valid(profile.Number, 20) ||
            !Valid(profile.City, 100) || profile.PostalCode == null || profile.PostalCode.Trim().Length != 4 ||
            !profile.PostalCode.Trim().All(char.IsAsciiDigit) || profile.Box?.Length > 20 ||
            profile.Description?.Length > 2000 || profile.Languages == null ||
            profile.Languages.Count == 0 || profile.Languages.Count > 4 ||
            profile.Languages.Any(l => l is not ("fr" or "nl" or "de" or "en")) ||
            profile.Languages.Distinct().Count() != profile.Languages.Count)
            throw new ArgumentException("Informations notariales invalides.");

        return _repository.SaveAsync(userId, profile with
        {
            Street = profile.Street.Trim(), Number = profile.Number.Trim(),
            City = profile.City.Trim(), PostalCode = profile.PostalCode.Trim(),
            Box = profile.Box?.Trim(), Description = profile.Description?.Trim()
        });
    }

    private static bool Valid(string? value, int max) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max;

    public Task RequestVerificationAsync(string userId) => _repository.RequestVerificationAsync(userId);
    public Task<IReadOnlyList<NotaryVerificationRequest>> GetRequestsAsync() => _repository.GetRequestsAsync();
    public Task DecideAsync(int notaryId, Guid requestId, bool approved) =>
        _repository.DecideAsync(notaryId, requestId, approved);
}
