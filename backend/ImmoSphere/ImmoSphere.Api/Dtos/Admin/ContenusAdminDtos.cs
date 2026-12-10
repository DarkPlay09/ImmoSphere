namespace ImmoSphere.Api.Dtos.Admin;

// ===== Demandes professionnelles (UC 39) =====

public sealed record DecisionDemandeProDto(string Statut, string? Motif, DateTimeOffset DateDecisionUtc);

public sealed record ApiDemandeProConflictError(string Code, string Message, DecisionDemandeProDto? Decision);

public sealed record DemandeProResumeDto(
    string Type,
    string Reference,
    string DemandeurPrenom,
    string DemandeurNom,
    string EntiteNom,
    string? Localite,
    string? CodePostal,
    DateTimeOffset? DateDemandeUtc,
    string Statut);

public sealed record CompteursDemandesProDto(int EnAttente, int Acceptees, int Refusees);

public sealed record PageDemandesProResponseDto(
    IReadOnlyList<DemandeProResumeDto> Elements,
    int Total,
    int Page,
    int TaillePage,
    int TotalPages,
    CompteursDemandesProDto Compteurs);

public sealed record JustificatifDemandeProDto(int Id, string NomFichier, string TypeContenu, long Taille);

public sealed record DemandeProDetailResponseDto(
    DemandeProResumeDto Demande,
    string? DemandeurEmail,
    string? DemandeurTelephone,
    string? Description,
    string? NumeroBce,
    IReadOnlyList<JustificatifDemandeProDto> Justificatifs,
    DecisionDemandeProDto? Decision);

public sealed record RefusDemandeProRequestDto(string? Motif);

// ===== FAQ (UC 38) =====

public sealed record TexteFaqDto(string? Question, string? Reponse);

public sealed record QuestionFaqAdminDto(int Id, string? Categorie, IReadOnlyDictionary<string, TexteFaqDto> Textes);

public sealed record PageFaqAdminResponseDto(
    IReadOnlyList<QuestionFaqAdminDto> Elements,
    int Total,
    int Page,
    int TaillePage,
    int TotalPages,
    IReadOnlyList<string> Categories);

public sealed record QuestionFaqAdminRequestDto(string? Categorie, IReadOnlyDictionary<string, TexteFaqDto?>? Textes);

// ===== Conditions d'utilisation (UC 36) =====

public sealed record VersionConditionsDto(
    int Id,
    IReadOnlyDictionary<string, string> Contenus,
    DateTimeOffset DateModificationUtc,
    DateTimeOffset? DatePublicationUtc);

public sealed record EtatConditionsResponseDto(VersionConditionsDto? Publiee, VersionConditionsDto? Brouillon);

public sealed record BrouillonConditionsRequestDto(IReadOnlyDictionary<string, string?>? Contenus);

public sealed record ConditionsPublieesResponseDto(string Langue, string Contenu, DateTimeOffset DatePublicationUtc);

// ===== Tableau de bord =====

public sealed record CompteursAdminDto(int DemandesPro, int UtilisateursSignales, int AnnoncesSignalees, int AvisSignales);

public sealed record SignalementRecentDto(
    string Type,
    int CibleId,
    string Titre,
    string Motif,
    string? Commentaire,
    DateTimeOffset DateSignalementUtc,
    int NombreSignalements,
    string Priorite);

public sealed record TableauDeBordAdminResponseDto(
    CompteursAdminDto Compteurs,
    IReadOnlyList<DemandeProResumeDto> DemandesRecentes,
    IReadOnlyList<SignalementRecentDto> SignalementsRecents);
