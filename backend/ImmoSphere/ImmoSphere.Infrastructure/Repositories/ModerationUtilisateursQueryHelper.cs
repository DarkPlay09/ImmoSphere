using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Infrastructure.Persistence.Entities;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>Projections, filtres, tri et conversions pures de <see cref="ModerationUtilisateursRepository"/>.</summary>
internal static class ModerationUtilisateursQueryHelper
{
    public sealed class LigneUtilisateurAdmin
    {
        public int Id { get; init; }
        public string Prenom { get; init; } = string.Empty;
        public string Nom { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public bool EstAdmin { get; init; }
        public bool EstNotaire { get; init; }
        public bool EstAgent { get; init; }
        public bool EstProprietaireRole { get; init; }
        public bool ACreeAnnonces { get; init; }
        public bool EstVerifie { get; init; }
        public DateTime? DateInscription { get; init; }
        public string? SuspensionActiveType { get; init; }
        public DateTime? DateFinSuspension { get; init; }
        public int NbSignalementsEnAttente { get; init; }
        public int NbSignalementsTotal { get; init; }
    }

    public static IQueryable<LigneUtilisateurAdmin> AppliquerFiltres(
        IQueryable<LigneUtilisateurAdmin> query,
        RechercheUtilisateursAdmin r)
    {
        if (!string.IsNullOrEmpty(r.Texte))
        {
            string motif = r.Texte.ToLower();
            query = query.Where(l =>
                (l.Prenom + " " + l.Nom).ToLower().Contains(motif)
                || (l.Nom + " " + l.Prenom).ToLower().Contains(motif)
                || l.Email.ToLower().Contains(motif));
        }

        query = r.Statut switch
        {
            FiltreStatutUtilisateur.Actifs => query.Where(l => l.SuspensionActiveType == null),
            FiltreStatutUtilisateur.Suspendus => query.Where(l => l.SuspensionActiveType != null),
            _ => query,
        };

        query = r.Signalements switch
        {
            FiltreSignalementUtilisateur.Signales => query.Where(l => l.NbSignalementsEnAttente > 0),
            FiltreSignalementUtilisateur.HautePriorite => query.Where(l => l.NbSignalementsEnAttente >= ReglesModerationAdmin.SeuilPrioriteHaute),
            FiltreSignalementUtilisateur.Aucun => query.Where(l => l.NbSignalementsTotal == 0),
            _ => query,
        };

        return r.TypeCompte switch
        {
            TypeCompteAdmin.Administrateur => query.Where(l => l.EstAdmin),
            TypeCompteAdmin.Notaire => query.Where(l => !l.EstAdmin && l.EstNotaire),
            TypeCompteAdmin.AgentImmobilier => query.Where(l => !l.EstAdmin && !l.EstNotaire && l.EstAgent),
            TypeCompteAdmin.ProprietaireParticulier => query.Where(l => !l.EstAdmin && !l.EstNotaire && !l.EstAgent && (l.EstProprietaireRole || l.ACreeAnnonces)),
            TypeCompteAdmin.Client => query.Where(l => !l.EstAdmin && !l.EstNotaire && !l.EstAgent && !l.EstProprietaireRole && !l.ACreeAnnonces),
            _ => query,
        };
    }

    public static IQueryable<LigneUtilisateurAdmin> AppliquerTri(
        IQueryable<LigneUtilisateurAdmin> query,
        TriUtilisateurAdmin tri) => tri switch
        {
            TriUtilisateurAdmin.Anciens => query.OrderBy(l => l.DateInscription == null).ThenBy(l => l.DateInscription).ThenBy(l => l.Id),
            TriUtilisateurAdmin.Signalements => query.OrderByDescending(l => l.NbSignalementsEnAttente).ThenByDescending(l => l.NbSignalementsTotal).ThenBy(l => l.Nom),
            TriUtilisateurAdmin.Nom => query.OrderBy(l => l.Nom).ThenBy(l => l.Prenom),
            _ => query.OrderBy(l => l.DateInscription == null).ThenByDescending(l => l.DateInscription).ThenByDescending(l => l.Id),
        };

    public static UtilisateurAdminResume ToResume(LigneUtilisateurAdmin l)
    {
        var type = ResoudreTypeCompte(l.EstAdmin, l.EstNotaire, l.EstAgent, l.EstProprietaireRole, l.ACreeAnnonces);
        TypeSuspension? suspType = l.SuspensionActiveType is null ? null : ParseTypeSuspension(l.SuspensionActiveType);
        return new UtilisateurAdminResume(
            l.Id, l.Prenom, l.Nom, l.Email, type, l.EstVerifie && (l.EstNotaire || l.EstAgent),
            ResoudreStatutCompte(suspType),
            l.DateFinSuspension.HasValue ? ToUtcOffset(l.DateFinSuspension.Value) : null,
            l.NbSignalementsEnAttente, l.NbSignalementsTotal,
            ReglesModerationAdmin.EvaluerPriorite(l.NbSignalementsEnAttente),
            l.DateInscription.HasValue ? ToUtcOffset(l.DateInscription.Value) : null);
    }

    public static TypeCompteAdmin ResoudreTypeCompte(bool admin, bool notaire, bool agent, bool proprioRole, bool aAnnonces) =>
        admin ? TypeCompteAdmin.Administrateur
        : notaire ? TypeCompteAdmin.Notaire
        : agent ? TypeCompteAdmin.AgentImmobilier
        : (proprioRole || aAnnonces) ? TypeCompteAdmin.ProprietaireParticulier
        : TypeCompteAdmin.Client;

    public static StatutCompteAdmin ResoudreStatutCompte(TypeSuspension? active) => active switch
    {
        TypeSuspension.Temporaire => StatutCompteAdmin.SuspenduTemporairement,
        TypeSuspension.Definitive => StatutCompteAdmin.SuspenduDefinitivement,
        _ => StatutCompteAdmin.Actif,
    };

    public static TypeSuspension ParseTypeSuspension(string raw) =>
        raw == ReglesModerationAdmin.TypeSuspensionDefinitive ? TypeSuspension.Definitive : TypeSuspension.Temporaire;

    public static SuspensionActive ToSuspensionActive(SuspensionUtilisateurEntity e) =>
        new(e.Id, ParseTypeSuspension(e.Type), e.Motif, ToUtcOffset(e.DateDebutUtc),
            e.DateFinUtc.HasValue ? ToUtcOffset(e.DateFinUtc.Value) : null);

    public static DateTimeOffset ToUtcOffset(DateTime dt) =>
        new(DateTime.SpecifyKind(dt, DateTimeKind.Utc));
}
