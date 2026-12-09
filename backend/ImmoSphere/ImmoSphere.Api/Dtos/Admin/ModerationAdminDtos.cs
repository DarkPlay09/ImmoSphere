using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Api.Dtos.Admin;

public sealed record DecisionModerationDto(string Motif, DateTimeOffset DateTraitementUtc);

public sealed record ApiModerationConflictError(
    string Code,
    string Message,
    DecisionModerationDto? Decision);

public sealed record SuspensionActiveDto(
    int Id,
    string Type,
    string Motif,
    DateTimeOffset DateDebutUtc,
    DateTimeOffset? DateFinUtc);

public sealed record HistoriqueSuspensionDto(
    int Id,
    string Type,
    string Motif,
    DateTimeOffset DateDebutUtc,
    DateTimeOffset? DateFinUtc,
    DateTimeOffset? DateLeveeUtc);

public sealed record SignalementUtilisateurDto(
    int Id,
    string Motif,
    string? Commentaire,
    DateTimeOffset DateSignalementUtc,
    string Statut);

public sealed record AvertissementUtilisateurDto(
    int Id,
    string Message,
    DateTimeOffset DateEnvoiUtc);

public sealed record UtilisateurAdminResumeDto(
    int Id,
    string Prenom,
    string Nom,
    string Email,
    string TypeCompte,
    bool EstVerifie,
    string StatutCompte,
    DateTimeOffset? DateFinSuspensionUtc,
    int NombreSignalementsEnAttente,
    int NombreSignalementsTotal,
    string Priorite,
    DateTimeOffset? DateInscriptionUtc);

public sealed record CompteursUtilisateursAdminDto(
    int Total,
    int Actifs,
    int Suspendus,
    int SignalesEnAttente);

public sealed record PageUtilisateursAdminResponseDto(
    IReadOnlyList<UtilisateurAdminResumeDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages,
    CompteursUtilisateursAdminDto Compteurs);

public sealed record UtilisateurAdminDetailResponseDto(
    int Id,
    string Prenom,
    string Nom,
    string Email,
    string? Telephone,
    string TypeCompte,
    IReadOnlyList<string> Roles,
    bool EstAdministrateur,
    bool PeutModerer,
    bool EstVerifie,
    string? AgenceNom,
    DateTimeOffset? DateInscriptionUtc,
    string StatutCompte,
    SuspensionActiveDto? SuspensionActive,
    IReadOnlyList<SignalementUtilisateurDto> Signalements,
    IReadOnlyList<AvertissementUtilisateurDto> Avertissements,
    IReadOnlyList<HistoriqueSuspensionDto> HistoriqueSuspensions);

public sealed record AvertirUtilisateurRequestDto(string? Message);

public sealed record SuspendreUtilisateurRequestDto(string? Type, int? DureeJours, string? Motif);

public sealed record MotifModerationRequestDto(string? Motif);

public sealed record SignalementContenuDto(
    int Id,
    string Motif,
    string? Commentaire,
    DateTimeOffset DateSignalementUtc,
    string Statut);

public sealed record AnnonceSignaleeResumeDto(
    int BienId,
    string Reference,
    string Titre,
    string? Localite,
    string? CodePostal,
    string? ImageUrl,
    decimal? Prix,
    string AnnonceurNom,
    string TypeAnnonceur,
    string MotifPrincipal,
    int NombreSignalements,
    string Priorite,
    DateTimeOffset DernierSignalementUtc,
    string Statut,
    DecisionModerationDto? Decision);

public sealed record CompteursAnnoncesSignaleesDto(int AExaminer, int Retirees);

public sealed record PageAnnoncesSignaleesResponseDto(
    IReadOnlyList<AnnonceSignaleeResumeDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages,
    CompteursAnnoncesSignaleesDto Compteurs);

public sealed record AnnonceSignaleeDetailResponseDto(
    int BienId,
    string Reference,
    string Titre,
    string? Description,
    string? Localite,
    string? CodePostal,
    string? TypeBien,
    string? TypeTransaction,
    decimal? Prix,
    string? ImageUrl,
    string AnnonceurNom,
    string AnnonceurEmail,
    string TypeAnnonceur,
    string Statut,
    int NombreSignalements,
    string Priorite,
    DecisionModerationDto? Decision,
    IReadOnlyList<SignalementContenuDto> Signalements);

public sealed record AvisSignaleResumeDto(
    int AvisId,
    string Reference,
    string AuteurPrenom,
    string AuteurNom,
    string AuteurRole,
    bool EstAcheteurVerifie,
    string ProfilEvalueNom,
    string ProfilEvalueType,
    int Note,
    string? Commentaire,
    DateTimeOffset DatePublicationUtc,
    string MotifPrincipal,
    int NombreSignalements,
    string Priorite,
    DateTimeOffset DernierSignalementUtc,
    string Statut,
    DecisionModerationDto? Decision);

public sealed record CompteursAvisSignalesDto(int AExaminer, int Supprimes);

public sealed record PageAvisSignalesResponseDto(
    IReadOnlyList<AvisSignaleResumeDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages,
    CompteursAvisSignalesDto Compteurs);

public sealed record AvisSignaleDetailResponseDto(
    int AvisId,
    string Reference,
    string AuteurPrenom,
    string AuteurNom,
    string? AuteurEmail,
    string AuteurRole,
    bool EstAcheteurVerifie,
    string ProfilEvalueNom,
    string ProfilEvalueType,
    int Note,
    string? Commentaire,
    DateTimeOffset DatePublicationUtc,
    string Statut,
    int NombreSignalements,
    string Priorite,
    DecisionModerationDto? Decision,
    IReadOnlyList<SignalementContenuDto> Signalements);

public sealed record ResultatSuppressionAvisResponseDto(
    int AvisId,
    DecisionModerationDto Decision,
    double? NouvelleNoteMoyenne,
    int NouveauNombreAvis);
