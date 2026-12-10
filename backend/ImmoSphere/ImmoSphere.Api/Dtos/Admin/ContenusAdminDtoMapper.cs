using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Core.ConditionsUtilisation;
using ImmoSphere.Domain.Core.Faq;

namespace ImmoSphere.Api.Dtos.Admin;

/// <summary>Conversion des demandes pro, de la FAQ, des conditions et du tableau de bord en DTO d'API.</summary>
public static class ContenusAdminDtoMapper
{
    public static DecisionDemandeProDto? ToDto(DecisionDemandePro? d) =>
        d is null ? null : new DecisionDemandeProDto(StatutCode(d.Statut), d.Motif, d.DateDecisionUtc);

    public static DemandeProResumeDto ToDto(DemandeProResume d) => new(
        ReglesDemandesPro.CodeType(d.Type), d.Reference, d.DemandeurPrenom, d.DemandeurNom, d.EntiteNom,
        d.Localite, d.CodePostal, d.DateDemandeUtc, StatutCode(d.Statut));

    public static PageDemandesProResponseDto ToDto(PageDemandesPro page) => new(
        page.Elements.Select(ToDto).ToList(), page.Total, page.Page, page.TaillePage, page.TotalPages,
        new CompteursDemandesProDto(page.Compteurs.EnAttente, page.Compteurs.Acceptees, page.Compteurs.Refusees));

    public static DemandeProDetailResponseDto ToDto(DemandeProDetail d) => new(
        ToDto(d.Resume), d.DemandeurEmail, d.DemandeurTelephone, d.Description, d.NumeroBce,
        d.Justificatifs.Select(j => new JustificatifDemandeProDto(j.Id, j.NomFichier, j.TypeContenu, j.Taille)).ToList(),
        ToDto(d.Decision));

    public static QuestionFaqAdminDto ToDto(QuestionFaqAdmin q) => new(
        q.Id, q.CodeCategorie, q.Textes.ToDictionary(t => t.Key, t => new TexteFaqDto(t.Value.Question, t.Value.Reponse)));

    public static PageFaqAdminResponseDto ToDto(PageQuestionsFaqAdmin page) => new(
        page.Elements.Select(ToDto).ToList(), page.Total, page.Page, page.TaillePage, page.TotalPages, page.Categories);

    public static IReadOnlyDictionary<string, TexteFaq?>? ToTextes(IReadOnlyDictionary<string, TexteFaqDto?>? textes) =>
        textes?.ToDictionary(
            t => t.Key,
            t => t.Value is null ? null : new TexteFaq(t.Value.Question ?? string.Empty, t.Value.Reponse ?? string.Empty));

    public static VersionConditionsDto? ToDto(VersionConditionsUtilisation? v) =>
        v is null ? null : new VersionConditionsDto(v.Id, v.Contenus, v.DateModificationUtc, v.DatePublicationUtc);

    public static EtatConditionsResponseDto ToDto(EtatConditionsUtilisation e) => new(ToDto(e.Publiee), ToDto(e.Brouillon));

    public static CompteursAdminDto ToDto(CompteursAdmin c) =>
        new(c.DemandesPro, c.UtilisateursSignales, c.AnnoncesSignalees, c.AvisSignales);

    public static TableauDeBordAdminResponseDto ToDto(TableauDeBordAdmin t) => new(
        ToDto(t.Compteurs),
        t.DemandesRecentes.Select(ToDto).ToList(),
        t.SignalementsRecents.Select(s => new SignalementRecentDto(
            TypeSignalementCode(s.Type), s.CibleId, s.Titre, s.Motif, s.Commentaire, s.DateSignalementUtc,
            s.NombreSignalements, s.Priorite == PrioriteModeration.Haute ? "haute" : "normale")).ToList());

    private static string StatutCode(StatutDemandePro s) => s switch
    {
        StatutDemandePro.Acceptee => "acceptee",
        StatutDemandePro.Refusee => "refusee",
        _ => "en_attente",
    };

    private static string TypeSignalementCode(TypeSignalementRecent t) => t switch
    {
        TypeSignalementRecent.Annonce => "annonce",
        TypeSignalementRecent.Avis => "avis",
        _ => "utilisateur",
    };
}
