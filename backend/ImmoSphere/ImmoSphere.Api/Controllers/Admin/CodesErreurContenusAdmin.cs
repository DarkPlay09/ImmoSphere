using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;

namespace ImmoSphere.Api.Controllers.Admin;

/// <summary>Traduit les erreurs des demandes pro, de la FAQ et des conditions en codes d'erreur stables.</summary>
internal static class CodesErreurContenusAdmin
{
    public static string Introuvable(RessourceContenuAdmin ressource) => ressource switch
    {
        RessourceContenuAdmin.Justificatif => ApiErrorCodes.SupportingDocumentNotFound,
        RessourceContenuAdmin.QuestionFaq => ApiErrorCodes.FaqNotFound,
        _ => ApiErrorCodes.ProRequestNotFound,
    };

    public static string Invalide(RegleContenuAdmin regle) => regle switch
    {
        RegleContenuAdmin.MotifRefusObligatoire => ApiErrorCodes.RejectionReasonRequired,
        RegleContenuAdmin.TexteTropLong => ApiErrorCodes.AdminTextTooLong,
        RegleContenuAdmin.QuestionObligatoire => ApiErrorCodes.FaqQuestionRequired,
        RegleContenuAdmin.ReponseObligatoire => ApiErrorCodes.FaqAnswerRequired,
        RegleContenuAdmin.TraductionIncomplete => ApiErrorCodes.FaqTranslationIncomplete,
        RegleContenuAdmin.CategorieInconnue => ApiErrorCodes.FaqCategoryUnknown,
        RegleContenuAdmin.ConditionsTexteObligatoire => ApiErrorCodes.TermsTextRequired,
        _ => ApiErrorCodes.InvalidAdminFilter,
    };
}
