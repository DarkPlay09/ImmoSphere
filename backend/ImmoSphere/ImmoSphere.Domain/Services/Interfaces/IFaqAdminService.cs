using ImmoSphere.Domain.Core.Faq;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Administration de la FAQ en 4 langues (UC 38, US 38.1 à 38.3).</summary>
public interface IFaqAdminService
{
    Task<PageQuestionsFaqAdmin> ListAsync(
        string currentIdentityUserId,
        string? recherche,
        string? categorie,
        int page,
        int taillePage,
        CancellationToken cancellationToken = default);

    Task<QuestionFaqAdmin> CreerAsync(
        string currentIdentityUserId,
        string? categorie,
        IReadOnlyDictionary<string, TexteFaq?>? textes,
        CancellationToken cancellationToken = default);

    Task<QuestionFaqAdmin> ModifierAsync(
        string currentIdentityUserId,
        int id,
        string? categorie,
        IReadOnlyDictionary<string, TexteFaq?>? textes,
        CancellationToken cancellationToken = default);

    Task SupprimerAsync(string currentIdentityUserId, int id, CancellationToken cancellationToken = default);
}
