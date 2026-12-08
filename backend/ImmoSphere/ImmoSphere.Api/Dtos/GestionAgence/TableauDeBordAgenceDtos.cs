using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Api.Dtos.GestionAgence;

/// <summary>Tableau de bord de l'agence (<c>GET /api/gestion/agence/tableau-de-bord</c>).</summary>
public sealed record TableauDeBordAgenceResponseDto(
    TableauDeBordAgenceCountsDto Counts,
    IReadOnlyList<RendezVousAgenceItemDto> PendingRequests,
    IReadOnlyList<AnnonceAgenceResponseDto> Listings);

/// <summary>
/// <c>ActiveListings</c> : annonces publiées ; <c>Drafts</c> : brouillons ; <c>PendingVisits</c> : demandes de visite
/// à venir en attente de confirmation ; <c>PendingModifications</c> : demandes de modification qui attendent l'agent.
/// </summary>
public sealed record TableauDeBordAgenceCountsDto(
    int ActiveListings,
    int Drafts,
    int PendingVisits,
    int PendingModifications);

public static class TableauDeBordAgenceDtoMapper
{
    public static TableauDeBordAgenceResponseDto ToDto(TableauDeBordAgence tableau) => new(
        new TableauDeBordAgenceCountsDto(
            tableau.Compteurs.AnnoncesActives,
            tableau.Compteurs.Brouillons,
            tableau.Compteurs.VisitesAConfirmer,
            tableau.Compteurs.ModificationsEnAttente),
        tableau.DemandesATraiter.Select(ToDemandeDto).ToList(),
        tableau.DernieresAnnonces.Select(AnnoncesAgenceDtoMapper.ToDto).ToList());

    /// <summary>Même forme que la page des rendez-vous, sans le téléphone ni l'e-mail du client que la carte n'affiche pas.</summary>
    private static RendezVousAgenceItemDto ToDemandeDto(RendezVousAgence demande)
    {
        var dto = RendezVousAgenceDtoMapper.ToDto(demande);
        return dto with { Client = dto.Client with { Phone = null, Email = null } };
    }
}
