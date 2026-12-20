namespace ImmoSphere.Domain.Core.Admin;

public enum PrioriteModeration
{
    Normale,
    Haute,
}

public enum StatutAnnonceModeration
{
    AExaminer,
    Retiree,
}

public enum StatutAvisModeration
{
    AExaminer,
    Supprime,
}

public enum TypeAnnonceurModeration
{
    Particulier,
    Agence,
}

public enum TypeProfilEvalueModeration
{
    Agence,
    Notaire,
    Agent,
    Particulier,
}

public sealed record DecisionModeration(
    string Motif,
    DateTimeOffset DateTraitementUtc);

public sealed record SignalementContenu(
    int Id,
    string Motif,
    string? Commentaire,
    DateTimeOffset DateSignalementUtc,
    string Statut);

public sealed record RechercheAnnoncesSignalees(
    string? Texte,
    StatutAnnonceModeration Statut,
    int Page,
    int TaillePage);

public sealed record AnnonceSignaleeResume(
    int BienId,
    string Reference,
    string Titre,
    string? Localite,
    string? CodePostal,
    string? ImageUrl,
    decimal? Prix,
    string AnnonceurNom,
    TypeAnnonceurModeration TypeAnnonceur,
    string MotifPrincipal,
    int NombreSignalements,
    PrioriteModeration Priorite,
    DateTimeOffset DernierSignalementUtc,
    StatutAnnonceModeration Statut,
    DecisionModeration? Decision);

public sealed record CompteursAnnoncesSignalees(
    int AExaminer,
    int Retirees);

public sealed record PageAnnoncesSignalees(
    IReadOnlyList<AnnonceSignaleeResume> Elements,
    int Total,
    int Page,
    int TaillePage,
    int TotalPages,
    CompteursAnnoncesSignalees Compteurs);

public sealed record AnnonceSignaleeDetail(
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
    TypeAnnonceurModeration TypeAnnonceur,
    StatutAnnonceModeration Statut,
    int NombreSignalements,
    PrioriteModeration Priorite,
    DecisionModeration? Decision,
    IReadOnlyList<SignalementContenu> Signalements);

public enum ResultatRetraitAnnonce
{
    Retiree,
    AnnonceIntrouvable,
    DejaRetiree,
}

public sealed record SortieRetraitAnnonce(
    ResultatRetraitAnnonce Resultat,
    DecisionModeration? Decision,
    string? TitreAnnonce,
    string? EmailAnnonceur,
    string? PrenomAnnonceur,
    int? AgenceId = null);

public sealed record RechercheAvisSignales(
    string? Texte,
    StatutAvisModeration Statut,
    int Page,
    int TaillePage);

public sealed record AvisSignaleResume(
    int AvisId,
    string Reference,
    string AuteurPrenom,
    string AuteurNom,
    string AuteurRole,
    bool EstAcheteurVerifie,
    string ProfilEvalueNom,
    TypeProfilEvalueModeration ProfilEvalueType,
    int Note,
    string? Commentaire,
    DateTimeOffset DatePublicationUtc,
    string MotifPrincipal,
    int NombreSignalements,
    PrioriteModeration Priorite,
    DateTimeOffset DernierSignalementUtc,
    StatutAvisModeration Statut,
    DecisionModeration? Decision);

public sealed record CompteursAvisSignales(
    int AExaminer,
    int Supprimes);

public sealed record PageAvisSignales(
    IReadOnlyList<AvisSignaleResume> Elements,
    int Total,
    int Page,
    int TaillePage,
    int TotalPages,
    CompteursAvisSignales Compteurs);

public sealed record AvisSignaleDetail(
    int AvisId,
    string Reference,
    string AuteurPrenom,
    string AuteurNom,
    string? AuteurEmail,
    string AuteurRole,
    bool EstAcheteurVerifie,
    string ProfilEvalueNom,
    TypeProfilEvalueModeration ProfilEvalueType,
    int Note,
    string? Commentaire,
    DateTimeOffset DatePublicationUtc,
    StatutAvisModeration Statut,
    int NombreSignalements,
    PrioriteModeration Priorite,
    DecisionModeration? Decision,
    IReadOnlyList<SignalementContenu> Signalements);

public enum ResultatSuppressionAvisStatut
{
    Supprime,
    AvisIntrouvable,
    DejaSupprime,
}

public sealed record ResultatSuppressionAvis(
    int AvisId,
    DecisionModeration Decision,
    double? NouvelleNoteMoyenne,
    int NouveauNombreAvis);

public sealed record SortieSuppressionAvis(
    ResultatSuppressionAvisStatut Statut,
    DecisionModeration? Decision,
    string? EmailAuteur,
    string? PrenomAuteur,
    string? ProfilEvalueNom,
    double? NouvelleNoteMoyenne,
    int NouveauNombreAvis);
