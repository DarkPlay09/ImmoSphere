using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>Conversions et utilitaires purs de <see cref="ModerationAvisRepository"/>.</summary>
internal static class ModerationAvisHelper
{
    public static (string Nom, TypeProfilEvalueModeration Type) ClasserProfil(
        string? agenceNom, string prenom, string nom, bool estNotaire, bool estAgent)
    {
        if (!string.IsNullOrWhiteSpace(agenceNom)) return (agenceNom, TypeProfilEvalueModeration.Agence);
        string complet = $"{prenom} {nom}".Trim();
        if (estNotaire) return (complet, TypeProfilEvalueModeration.Notaire);
        if (estAgent) return (complet, TypeProfilEvalueModeration.Agent);
        return (complet, TypeProfilEvalueModeration.Particulier);
    }

    public static string ProfilTypeToCode(TypeProfilEvalueModeration t) => t switch
    {
        TypeProfilEvalueModeration.Agence => "agence",
        TypeProfilEvalueModeration.Notaire => "notaire",
        TypeProfilEvalueModeration.Agent => "agent",
        _ => "particulier",
    };

    public static TypeProfilEvalueModeration ParseProfilType(string code) => code switch
    {
        "agence" => TypeProfilEvalueModeration.Agence,
        "notaire" => TypeProfilEvalueModeration.Notaire,
        "agent" => TypeProfilEvalueModeration.Agent,
        _ => TypeProfilEvalueModeration.Particulier,
    };

    public static AvisSignaleResume ToResumeArchive(DecisionModerationAvisEntity d) => new(
        d.AvisId, FormaterReference(d.AvisId),
        d.AuteurPrenom, d.AuteurNom, d.AuteurRole, d.EstAcheteurVerifie,
        d.ProfilEvalueNom, ParseProfilType(d.ProfilEvalueType),
        d.Note, d.Commentaire, ToUtcOffset(d.DatePublicationUtc),
        d.MotifPrincipal, d.NombreSignalements,
        ReglesModerationAdmin.EvaluerPriorite(d.NombreSignalements),
        ToUtcOffset(d.DernierSignalementUtc),
        StatutAvisModeration.Supprime,
        new DecisionModeration(d.MotifDecision, ToUtcOffset(d.DateTraitementUtc)));

    public static AvisSignaleDetail ToDetailArchive(DecisionModerationAvisEntity archive) => new(
        archive.AvisId, FormaterReference(archive.AvisId),
        archive.AuteurPrenom, archive.AuteurNom, null, archive.AuteurRole, archive.EstAcheteurVerifie,
        archive.ProfilEvalueNom, ParseProfilType(archive.ProfilEvalueType),
        archive.Note, archive.Commentaire, ToUtcOffset(archive.DatePublicationUtc),
        StatutAvisModeration.Supprime, archive.NombreSignalements,
        ReglesModerationAdmin.EvaluerPriorite(archive.NombreSignalements),
        new DecisionModeration(archive.MotifDecision, ToUtcOffset(archive.DateTraitementUtc)),
        []);

    public static DecisionModerationAvisEntity CreerArchive(
        AvisEntity avis,
        string auteurRole,
        string profilNom,
        TypeProfilEvalueModeration profilType,
        IReadOnlyList<SignalementAvisEntity> signalements,
        int adminId,
        string motif,
        DateTimeOffset nowUtc) => new()
        {
            AvisId = avis.Id,
            AuteurPrenom = avis.Auteur?.Prenom ?? string.Empty,
            AuteurNom = avis.Auteur?.Nom ?? string.Empty,
            AuteurRole = auteurRole,
            EstAcheteurVerifie = avis.VenteId.HasValue,
            ProfilEvalueNom = profilNom,
            ProfilEvalueType = ProfilTypeToCode(profilType),
            Note = avis.NbEtoiles ?? 0,
            Commentaire = avis.Libelle,
            DatePublicationUtc = DateTime.SpecifyKind(avis.DatePublication, DateTimeKind.Utc),
            MotifPrincipal = signalements.FirstOrDefault()?.Motif ?? ReferentielSignalementAvis.MotifAutre,
            NombreSignalements = signalements.Count,
            DernierSignalementUtc = DateTime.SpecifyKind(
                signalements.FirstOrDefault()?.DateSignalement ?? nowUtc.UtcDateTime, DateTimeKind.Utc),
            MotifDecision = motif,
            DateTraitementUtc = nowUtc.UtcDateTime,
            AdminId = adminId,
        };

    public static string FormaterReference(int avisId) => $"AV-{avisId:D4}";

    public static DateTimeOffset ToUtcOffset(DateTime dt) => new(DateTime.SpecifyKind(dt, DateTimeKind.Utc));

    public static bool EstConflitConcurrencePostgres(DbUpdateException ex) =>
        ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.SerializationFailure
        };
}
