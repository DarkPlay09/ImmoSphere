using ImmoSphere.Domain.Core.Faq;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Règles de saisie de la FAQ (UC 38) : question et réponse françaises obligatoires (repli de la FAQ publique),
/// une autre langue est soit complète (question et réponse), soit laissée vide.
/// </summary>
public sealed class FaqAdminService : IFaqAdminService
{
    private const string MessageQuestionIntrouvable = "Question introuvable.";

    private readonly IAdminAccesService _accesService;
    private readonly IFaqAdminRepository _repository;

    public FaqAdminService(IAdminAccesService accesService, IFaqAdminRepository repository)
    {
        _accesService = accesService;
        _repository = repository;
    }

    public async Task<PageQuestionsFaqAdmin> ListAsync(
        string currentIdentityUserId,
        string? recherche,
        string? categorie,
        int page,
        int taillePage,
        CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        ValidationModerationAdmin.ValiderPagination(page, taillePage);

        var criteres = new RechercheFaqAdmin(
            ValidationModerationAdmin.NormaliserRecherche(recherche),
            NormaliserCategorie(categorie),
            page,
            taillePage);
        return await _repository.ListAsync(criteres, cancellationToken);
    }

    public async Task<QuestionFaqAdmin> CreerAsync(
        string currentIdentityUserId,
        string? categorie,
        IReadOnlyDictionary<string, TexteFaq?>? textes,
        CancellationToken cancellationToken = default)
    {
        var admin = await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        var saisie = await ValiderSaisieAsync(categorie, textes, cancellationToken);
        return await _repository.CreerAsync(admin.Id, saisie, cancellationToken);
    }

    public async Task<QuestionFaqAdmin> ModifierAsync(
        string currentIdentityUserId,
        int id,
        string? categorie,
        IReadOnlyDictionary<string, TexteFaq?>? textes,
        CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        var saisie = await ValiderSaisieAsync(categorie, textes, cancellationToken);
        return await _repository.ModifierAsync(id, saisie, cancellationToken)
            ?? throw new ContenuAdminIntrouvableException(RessourceContenuAdmin.QuestionFaq, MessageQuestionIntrouvable);
    }

    public async Task SupprimerAsync(string currentIdentityUserId, int id, CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        if (!await _repository.SupprimerAsync(id, cancellationToken))
        {
            throw new ContenuAdminIntrouvableException(RessourceContenuAdmin.QuestionFaq, MessageQuestionIntrouvable);
        }
    }

    private async Task<SaisieQuestionFaq> ValiderSaisieAsync(
        string? categorie,
        IReadOnlyDictionary<string, TexteFaq?>? textes,
        CancellationToken cancellationToken)
    {
        var textesValides = ValiderTextes(textes);
        string? codeCategorie = NormaliserCategorie(categorie);
        if (codeCategorie is not null && !await _repository.CategorieExisteAsync(codeCategorie, cancellationToken))
        {
            throw new ContenuAdminInvalideException(RegleContenuAdmin.CategorieInconnue, "Catégorie de FAQ inconnue.");
        }

        return new SaisieQuestionFaq(codeCategorie, textesValides);
    }

    internal static Dictionary<string, TexteFaq> ValiderTextes(IReadOnlyDictionary<string, TexteFaq?>? textes)
    {
        var resultat = new Dictionary<string, TexteFaq>();
        foreach (string langue in LanguesFaq.Supportees)
        {
            TexteFaq? texte = textes?.FirstOrDefault(t => string.Equals(t.Key?.Trim(), langue, StringComparison.OrdinalIgnoreCase)).Value;
            string question = (texte?.Question ?? string.Empty).Trim();
            string reponse = (texte?.Reponse ?? string.Empty).Trim();

            if (langue == LanguesFaq.Francais)
            {
                ExigerTexte(question, RegleContenuAdmin.QuestionObligatoire);
                ExigerTexte(reponse, RegleContenuAdmin.ReponseObligatoire);
            }
            else if (question.Length == 0 && reponse.Length == 0)
            {
                continue;
            }
            else if (question.Length == 0 || reponse.Length == 0)
            {
                throw new ContenuAdminInvalideException(
                    RegleContenuAdmin.TraductionIncomplete,
                    "Une traduction doit contenir la question et la réponse.");
            }

            ExigerLongueur(question, ReglesFaqAdmin.LongueurMaxQuestion);
            ExigerLongueur(reponse, ReglesFaqAdmin.LongueurMaxReponse);
            resultat[langue] = new TexteFaq(question, reponse);
        }

        return resultat;
    }

    private static void ExigerTexte(string texte, RegleContenuAdmin regle)
    {
        if (texte.Length == 0)
        {
            throw new ContenuAdminInvalideException(regle, "La question et la réponse en français sont obligatoires.");
        }
    }

    private static void ExigerLongueur(string texte, int longueurMax)
    {
        if (texte.Length > longueurMax)
        {
            throw new ContenuAdminInvalideException(
                RegleContenuAdmin.TexteTropLong,
                $"Un texte ne peut pas dépasser {longueurMax} caractères.");
        }
    }

    private static string? NormaliserCategorie(string? categorie) =>
        string.IsNullOrWhiteSpace(categorie) ? null : categorie.Trim();
}
