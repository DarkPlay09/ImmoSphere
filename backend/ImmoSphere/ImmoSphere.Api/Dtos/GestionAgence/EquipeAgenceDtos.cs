using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Api.Dtos.GestionAgence;

/// <summary>
/// Agent de l'équipe (<c>GET /api/gestion/agence/equipe</c>), réservé au gestionnaire de la même agence.
/// Seules des coordonnées professionnelles sont exposées ; aucun identifiant de compte Identity.
/// </summary>
public sealed class MembreEquipeResponseDto
{
    public int Id { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string? PhotoUrl { get; init; }

    /// <summary>Code stable : <c>AGENT_GESTIONNAIRE</c> ou <c>AGENT_IMMOBILIER</c>.</summary>
    public string Role { get; init; } = string.Empty;

    public string? Email { get; init; }
    public string? Phone { get; init; }
    public int AssignedPropertiesCount { get; init; }

    /// <summary>Code stable : <c>ACTIF</c> ou <c>EN_ATTENTE</c> (e-mail du compte pas encore confirmé).</summary>
    public string Status { get; init; } = string.Empty;
}

public static class EquipeAgenceDtoMapper
{
    public static MembreEquipeResponseDto ToDto(MembreEquipeAgence membre) => new()
    {
        Id = membre.Id,
        FirstName = membre.Prenom,
        LastName = membre.Nom,
        PhotoUrl = membre.Photo,
        Role = ReferentielEquipeAgence.CodeRole(membre.Role),
        Email = membre.Contact.Email,
        Phone = membre.Contact.Telephone,
        AssignedPropertiesCount = membre.NombreBiens,
        Status = membre.Statut == StatutMembreEquipe.Actif ? "ACTIF" : "EN_ATTENTE",
    };
}
