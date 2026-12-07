using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;

namespace ImmoSphere.Api.Dtos.Avis;

/// <summary>Corps JSON de <c>POST /api/avis/{avisId}/signalement</c> et <c>POST /api/gestion/agence/avis/{avisId}/signalement</c>.</summary>
public sealed record SignalerAvisRequestDto(string? Motif, string? Commentaire);

/// <summary>
/// Réponse renvoyée après enregistrement d'un signalement.
/// Aucune identité d'utilisateur n'est exposée.
/// </summary>
public sealed record SignalementAvisResponseDto(
    int Id,
    int AvisId,
    string Motif,
    string? Commentaire,
    DateTime ReportedAt,
    string Status);

/// <summary>Mapping du signalement métier vers sa réponse HTTP et ses codes d'erreur stables.</summary>
public static class SignalementAvisDtoMapper
{
    public static SignalementAvisResponseDto ToDto(SignalementAvis signalement) => new(
        signalement.Id,
        signalement.AvisId,
        signalement.Motif,
        signalement.Commentaire,
        signalement.DateSignalement,
        signalement.Statut);

    public static string CodeErreur(RegleSignalementAvis regle) => regle switch
    {
        RegleSignalementAvis.MotifRequis => ApiErrorCodes.ReportReasonRequired,
        RegleSignalementAvis.MotifInconnu => ApiErrorCodes.ReportReasonInvalid,
        _ => ApiErrorCodes.ReportCommentTooLong,
    };
}
