using ImmoSphere.Domain.Core.Faq;

namespace ImmoSphere.Domain.Repository;

/// <summary>Écriture et liste de la FAQ dans les 4 langues pour l'administrateur (UC 38).</summary>
public interface IFaqAdminRepository
{
    Task<PageQuestionsFaqAdmin> ListAsync(RechercheFaqAdmin recherche, CancellationToken cancellationToken = default);

    Task<bool> CategorieExisteAsync(string codeCategorie, CancellationToken cancellationToken = default);

    Task<QuestionFaqAdmin> CreerAsync(int adminId, SaisieQuestionFaq saisie, CancellationToken cancellationToken = default);

    /// <summary>Renvoie null si la question n'existe pas.</summary>
    Task<QuestionFaqAdmin?> ModifierAsync(int id, SaisieQuestionFaq saisie, CancellationToken cancellationToken = default);

    /// <summary>Renvoie false si la question n'existe pas (ou a déjà été retirée).</summary>
    Task<bool> SupprimerAsync(int id, CancellationToken cancellationToken = default);
}
