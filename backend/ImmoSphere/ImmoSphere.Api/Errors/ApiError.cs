namespace ImmoSphere.Api.Errors;

/// <summary>
/// Corps JSON d'une erreur métier : <c>{ "code": "...", "message": "..." }</c>.
/// <see cref="Code"/> est un identifiant stable en majuscules (à utiliser côté front),
/// <see cref="Message"/> un texte lisible qui peut changer.
/// Format provisoire, à aligner avec KAN-246 (gestion globale des erreurs).
/// </summary>
public record ApiError(string Code, string Message);

/// <summary>Codes d'erreur stables renvoyés par l'API.</summary>
public static class ApiErrorCodes
{
    public const string AgenceNotFound = "AGENCE_NOT_FOUND";
    public const string BienNotFound = "BIEN_NOT_FOUND";
    public const string PropertyNotOwned = "PROPERTY_NOT_OWNED";
    public const string BienSoldNotEditable = "BIEN_SOLD_NOT_EDITABLE";
    public const string BienSoldOnly = "BIEN_SOLD_ONLY";
    public const string AgentNotInAgency = "AGENT_NOT_IN_AGENCY";
    public const string AgentNotActive = "AGENT_NOT_ACTIVE";
    public const string InvalidRegion = "INVALID_REGION";
    public const string InvalidSort = "INVALID_SORT";
    public const string InvalidPage = "INVALID_PAGE";
    public const string InvalidPageSize = "INVALID_PAGE_SIZE";
    public const string SearchTooLong = "SEARCH_TOO_LONG";
    public const string FaqCategoryUnknown = "FAQ_CATEGORY_UNKNOWN";
    public const string AuthenticationRequired = "AUTHENTICATION_REQUIRED";
    public const string CurrentPasswordIncorrect = "CURRENT_PASSWORD_INCORRECT";
    public const string PasswordTooWeak = "PASSWORD_TOO_WEAK";
    public const string AvisCommentRequired = "AVIS_COMMENT_REQUIRED";
    public const string AvisCommentTooLong = "AVIS_COMMENT_TOO_LONG";
    public const string AvisRatingInvalid = "AVIS_RATING_INVALID";
    public const string VenteNotFound = "VENTE_NOT_FOUND";
    public const string AvisAlreadyExists = "AVIS_ALREADY_EXISTS";
    public const string AvisNotFound = "AVIS_NOT_FOUND";
    public const string AvisReplyRequired = "AVIS_REPLY_REQUIRED";
    public const string AvisAlreadyAnswered = "AVIS_ALREADY_ANSWERED";
    public const string AvisReplyNotFound = "AVIS_REPLY_NOT_FOUND";
    public const string AvisAlreadyReported = "AVIS_ALREADY_REPORTED";
    public const string CannotReportOwnReview = "CANNOT_REPORT_OWN_REVIEW";
    public const string ReportReasonRequired = "REPORT_REASON_REQUIRED";
    public const string ReportReasonInvalid = "REPORT_REASON_INVALID";
    public const string ReportCommentTooLong = "REPORT_COMMENT_TOO_LONG";
    public const string AgenceManagerRequired = "AGENCE_MANAGER_REQUIRED";
    public const string AgenceNameRequired = "AGENCE_NAME_REQUIRED";
    public const string AgenceNameTooLong = "AGENCE_NAME_TOO_LONG";
    public const string AgenceTextTooLong = "AGENCE_TEXT_TOO_LONG";
    public const string AgenceDescriptionTooLong = "AGENCE_DESCRIPTION_TOO_LONG";
    public const string AgencePostalCodeInvalid = "AGENCE_POSTAL_CODE_INVALID";
    public const string AgencePhoneInvalid = "AGENCE_PHONE_INVALID";
    public const string AgenceEmailInvalid = "AGENCE_EMAIL_INVALID";
    public const string AgenceWebsiteInvalid = "AGENCE_WEBSITE_INVALID";
    public const string AgenceFoundedYearInvalid = "AGENCE_FOUNDED_YEAR_INVALID";
    public const string AgenceValueUnknown = "AGENCE_VALUE_UNKNOWN";
    public const string AgenceListTooLong = "AGENCE_LIST_TOO_LONG";
    public const string AgenceServicesLimitExceeded = "AGENCE_SERVICES_LIMIT_EXCEEDED";
    public const string AgenceLogoInvalid = "AGENCE_LOGO_INVALID";
    public const string AgenceLogoTooLarge = "AGENCE_LOGO_TOO_LARGE";
    public const string AgentNotFound = "AGENT_NOT_FOUND";
    public const string AgentEmailInvalid = "AGENT_EMAIL_INVALID";
    public const string AgentAlreadyInYourAgency = "AGENT_ALREADY_IN_YOUR_AGENCY";
    public const string AgentAlreadyInAnotherAgency = "AGENT_ALREADY_IN_ANOTHER_AGENCY";
    public const string LastManagerCannotBeRemoved = "LAST_MANAGER_CANNOT_BE_REMOVED";
    public const string AgenceLastManager = "AGENCE_LAST_MANAGER";
    public const string CannotRemoveSelf = "CANNOT_REMOVE_SELF";
    public const string AgentHasListings = "AGENT_HAS_LISTINGS";
    public const string AgentAlreadyManager = "AGENT_ALREADY_MANAGER";
    public const string AgentNotManager = "AGENT_NOT_MANAGER";
    public const string SubscriptionAlreadyCancelled = "SUBSCRIPTION_ALREADY_CANCELLED";
    public const string NoActiveSubscription = "NO_ACTIVE_SUBSCRIPTION";
    public const string PlanNotFound = "PLAN_NOT_FOUND";
    public const string PlanNotSubscribable = "PLAN_NOT_SUBSCRIBABLE";
    public const string SubscriptionAlreadyActive = "SUBSCRIPTION_ALREADY_ACTIVE";
    public const string SubscriptionChanged = "SUBSCRIPTION_CHANGED";
    public const string PaymentDeclined = "PAYMENT_DECLINED";
    public const string PremiumRequired = "PREMIUM_REQUIRED";
    public const string PersonalSubscriptionOnly = "PERSONAL_SUBSCRIPTION_ONLY";
    public const string AdminRequired = "ADMIN_REQUIRED";
    public const string AdminUserNotFound = "ADMIN_USER_NOT_FOUND";
    public const string AdminAlreadyExists = "ADMIN_ALREADY_EXISTS";
    public const string AccountAlreadyHasRole = "ACCOUNT_ALREADY_HAS_ROLE";
    public const string LastAdminCannotBeRemoved = "LAST_ADMIN_CANNOT_BE_REMOVED";
    public const string AdminAlreadyRevoked = "ADMIN_ALREADY_REVOKED";
    public const string AccountSuspended = "ACCOUNT_SUSPENDED";
    public const string CannotModerateAdmin = "CANNOT_MODERATE_ADMIN";
    public const string UserAlreadySuspended = "USER_ALREADY_SUSPENDED";
    public const string UserNotSuspended = "USER_NOT_SUSPENDED";
    public const string ListingNotFound = "LISTING_NOT_FOUND";
    public const string ListingAlreadyRemoved = "LISTING_ALREADY_REMOVED";
    public const string ReviewNotFound = "REVIEW_NOT_FOUND";
    public const string ReviewAlreadyDeleted = "REVIEW_ALREADY_DELETED";
    public const string ModerationReasonRequired = "MODERATION_REASON_REQUIRED";
    public const string WarningMessageRequired = "WARNING_MESSAGE_REQUIRED";
    public const string ModerationTextTooLong = "MODERATION_TEXT_TOO_LONG";
    public const string InvalidSuspensionType = "INVALID_SUSPENSION_TYPE";
    public const string InvalidSuspensionDuration = "INVALID_SUSPENSION_DURATION";
    public const string InvalidModerationFilter = "INVALID_MODERATION_FILTER";
    public const string ProRequestNotFound = "PRO_REQUEST_NOT_FOUND";
    public const string AgencyCreationConflict = "AGENCY_CREATION_CONFLICT";
    public const string ProRequestAlreadyProcessed = "PRO_REQUEST_ALREADY_PROCESSED";
    public const string RejectionReasonRequired = "REJECTION_REASON_REQUIRED";
    public const string SupportingDocumentNotFound = "SUPPORTING_DOCUMENT_NOT_FOUND";
    public const string InvalidAdminFilter = "INVALID_ADMIN_FILTER";
    public const string AdminTextTooLong = "ADMIN_TEXT_TOO_LONG";
    public const string FaqNotFound = "FAQ_NOT_FOUND";
    public const string FaqQuestionRequired = "FAQ_QUESTION_REQUIRED";
    public const string FaqAnswerRequired = "FAQ_ANSWER_REQUIRED";
    public const string FaqTranslationIncomplete = "FAQ_TRANSLATION_INCOMPLETE";
    public const string TermsTextRequired = "TERMS_TEXT_REQUIRED";
    public const string TermsNoDraft = "TERMS_NO_DRAFT";
    public const string TermsNotPublished = "TERMS_NOT_PUBLISHED";
    public const string MortgageRatesUnavailable = "MORTGAGE_RATES_UNAVAILABLE";
}
