using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Api.Dtos.GestionAgence;

/// <summary>Corps de <c>POST /api/gestion/agence/equipe</c> : l'adresse e-mail exacte du professionnel à ajouter.</summary>
public sealed class AjoutAgentRequestDto
{
    public string? Email { get; init; }
}

/// <summary>
/// Professionnel trouvé par <c>GET /api/gestion/agence/equipe/candidat</c>. L'agence d'un professionnel
/// déjà rattaché ailleurs n'est jamais nommée ; aucun identifiant de compte Identity.
/// </summary>
public sealed class CandidatEquipeResponseDto
{
    public int Id { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;

    /// <summary>Code stable : <c>AGENT_GESTIONNAIRE</c> ou <c>AGENT_IMMOBILIER</c>.</summary>
    public string Role { get; init; } = string.Empty;

    /// <summary>Code stable : <c>AUCUNE_AGENCE</c>, <c>DEJA_DANS_VOTRE_AGENCE</c> ou <c>AUTRE_AGENCE</c>.</summary>
    public string Status { get; init; } = string.Empty;
}

public static class RattachementAgentDtoMapper
{
    public static CandidatEquipeResponseDto ToDto(CandidatEquipeAgence candidat) => new()
    {
        Id = candidat.Id,
        FirstName = candidat.Prenom,
        LastName = candidat.Nom,
        Email = candidat.Email,
        Role = ReferentielEquipeAgence.CodeRole(candidat.Role),
        Status = candidat.Etat switch
        {
            EtatRattachementProfessionnel.AucuneAgence => "AUCUNE_AGENCE",
            EtatRattachementProfessionnel.DejaDansVotreAgence => "DEJA_DANS_VOTRE_AGENCE",
            _ => "AUTRE_AGENCE",
        },
    };
}
