using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Api.Dtos.Admin;

/// <summary>Conversion des modèles de domaine de modération (UC 32, 33, 34) en DTO d'API.</summary>
public static class ModerationAdminDtoMapper
{
    public static DecisionModerationDto? ToDto(DecisionModeration? d) =>
        d is null ? null : new DecisionModerationDto(d.Motif, d.DateTraitementUtc);

    public static SuspensionActiveDto ToDto(SuspensionActive s) =>
        new(s.Id, TypeSuspensionCode(s.Type), s.Motif, s.DateDebutUtc, s.DateFinUtc);

    public static AvertissementUtilisateurDto ToDto(AvertissementUtilisateur a) =>
        new(a.Id, a.Message, a.DateEnvoiUtc);

    public static PageUtilisateursAdminResponseDto ToDto(PageUtilisateursAdmin page) =>
        new(
            page.Elements.Select(ToDto).ToList(),
            page.Total, page.Page, page.TaillePage, page.TotalPages,
            new CompteursUtilisateursAdminDto(
                page.Compteurs.Total, page.Compteurs.Actifs, page.Compteurs.Suspendus, page.Compteurs.SignalesEnAttente));

    public static UtilisateurAdminResumeDto ToDto(UtilisateurAdminResume u) =>
        new(
            u.Id, u.Prenom, u.Nom, u.Email,
            TypeCompteCode(u.TypeCompte), u.EstVerifie, StatutCompteCode(u.StatutCompte),
            u.DateFinSuspensionUtc, u.NombreSignalementsEnAttente, u.NombreSignalementsTotal,
            PrioriteCode(u.Priorite), u.DateInscriptionUtc);

    public static UtilisateurAdminDetailResponseDto ToDto(UtilisateurAdminDetail d) =>
        new(
            d.Id, d.Prenom, d.Nom, d.Email, d.Telephone,
            TypeCompteCode(d.TypeCompte), d.Roles, d.EstAdministrateur, !d.EstAdministrateur,
            d.EstVerifie, d.AgenceNom, d.DateInscriptionUtc, StatutCompteCode(d.StatutCompte),
            d.SuspensionActive is null ? null : ToDto(d.SuspensionActive),
            d.Signalements.Select(s => new SignalementUtilisateurDto(s.Id, s.Motif, s.Commentaire, s.DateSignalementUtc, s.Statut)).ToList(),
            d.Avertissements.Select(ToDto).ToList(),
            d.HistoriqueSuspensions.Select(h => new HistoriqueSuspensionDto(h.Id, TypeSuspensionCode(h.Type), h.Motif, h.DateDebutUtc, h.DateFinUtc, h.DateLeveeUtc)).ToList());

    public static PageAnnoncesSignaleesResponseDto ToDto(PageAnnoncesSignalees p) =>
        new(
            p.Elements.Select(a => new AnnonceSignaleeResumeDto(
                a.BienId, a.Reference, a.Titre, a.Localite, a.CodePostal, a.ImageUrl, a.Prix,
                a.AnnonceurNom, a.TypeAnnonceur == TypeAnnonceurModeration.Agence ? "agence" : "particulier",
                a.MotifPrincipal, a.NombreSignalements, PrioriteCode(a.Priorite), a.DernierSignalementUtc,
                a.Statut == StatutAnnonceModeration.Retiree ? "retiree" : "a_examiner", ToDto(a.Decision))).ToList(),
            p.Total, p.Page, p.TaillePage, p.TotalPages,
            new CompteursAnnoncesSignaleesDto(p.Compteurs.AExaminer, p.Compteurs.Retirees));

    public static AnnonceSignaleeDetailResponseDto ToDto(AnnonceSignaleeDetail d) =>
        new(
            d.BienId, d.Reference, d.Titre, d.Description, d.Localite, d.CodePostal,
            d.TypeBien, d.TypeTransaction, d.Prix, d.ImageUrl, d.AnnonceurNom, d.AnnonceurEmail,
            d.TypeAnnonceur == TypeAnnonceurModeration.Agence ? "agence" : "particulier",
            d.Statut == StatutAnnonceModeration.Retiree ? "retiree" : "a_examiner",
            d.NombreSignalements, PrioriteCode(d.Priorite), ToDto(d.Decision),
            d.Signalements.Select(ToDto).ToList());

    public static PageAvisSignalesResponseDto ToDto(PageAvisSignales p) =>
        new(
            p.Elements.Select(a => new AvisSignaleResumeDto(
                a.AvisId, a.Reference, a.AuteurPrenom, a.AuteurNom, a.AuteurRole, a.EstAcheteurVerifie,
                a.ProfilEvalueNom, ProfilTypeCode(a.ProfilEvalueType), a.Note, a.Commentaire,
                a.DatePublicationUtc, a.MotifPrincipal, a.NombreSignalements, PrioriteCode(a.Priorite),
                a.DernierSignalementUtc, a.Statut == StatutAvisModeration.Supprime ? "supprime" : "a_examiner",
                ToDto(a.Decision))).ToList(),
            p.Total, p.Page, p.TaillePage, p.TotalPages,
            new CompteursAvisSignalesDto(p.Compteurs.AExaminer, p.Compteurs.Supprimes));

    public static AvisSignaleDetailResponseDto ToDto(AvisSignaleDetail d) =>
        new(
            d.AvisId, d.Reference, d.AuteurPrenom, d.AuteurNom, d.AuteurEmail, d.AuteurRole,
            d.EstAcheteurVerifie, d.ProfilEvalueNom, ProfilTypeCode(d.ProfilEvalueType),
            d.Note, d.Commentaire, d.DatePublicationUtc,
            d.Statut == StatutAvisModeration.Supprime ? "supprime" : "a_examiner",
            d.NombreSignalements, PrioriteCode(d.Priorite), ToDto(d.Decision),
            d.Signalements.Select(ToDto).ToList());

    public static ResultatSuppressionAvisResponseDto ToDto(ResultatSuppressionAvis r) =>
        new(r.AvisId, ToDto(r.Decision)!, r.NouvelleNoteMoyenne, r.NouveauNombreAvis);

    private static SignalementContenuDto ToDto(SignalementContenu s) =>
        new(s.Id, s.Motif, s.Commentaire, s.DateSignalementUtc, s.Statut);

    private static string TypeSuspensionCode(TypeSuspension t) =>
        t == TypeSuspension.Definitive ? ReglesModerationAdmin.TypeSuspensionDefinitive : ReglesModerationAdmin.TypeSuspensionTemporaire;

    private static string PrioriteCode(PrioriteModeration p) =>
        p == PrioriteModeration.Haute ? "haute" : "normale";

    private static string TypeCompteCode(TypeCompteAdmin t) => t switch
    {
        TypeCompteAdmin.ProprietaireParticulier => "proprietaire",
        TypeCompteAdmin.AgentImmobilier => "agent",
        TypeCompteAdmin.Notaire => "notaire",
        TypeCompteAdmin.Administrateur => "administrateur",
        _ => "client",
    };

    private static string StatutCompteCode(StatutCompteAdmin s) => s switch
    {
        StatutCompteAdmin.SuspenduTemporairement => "suspendu_temporairement",
        StatutCompteAdmin.SuspenduDefinitivement => "suspendu_definitivement",
        _ => "actif",
    };

    private static string ProfilTypeCode(TypeProfilEvalueModeration t) => t switch
    {
        TypeProfilEvalueModeration.Agence => "agence",
        TypeProfilEvalueModeration.Notaire => "notaire",
        TypeProfilEvalueModeration.Agent => "agent",
        _ => "particulier",
    };
}
