using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Tableau de bord de l'agence (UC26, US 26.9). Aucune logique de comptage propre : les chiffres et les listes
/// viennent des services des pages « Mes annonces » (US 26.3) et « Rendez-vous » (US 26.4 et 26.5),
/// qui vérifient chacun que l'utilisateur est le gestionnaire de l'agence.
/// </summary>
public sealed class TableauDeBordAgenceService : ITableauDeBordAgenceService
{
    private const string TriPlusRecentes = "RECENTES";
    private const string StatutATraiter = "A_TRAITER";

    private readonly IAnnoncesAgenceService _annoncesService;
    private readonly IRendezVousAgenceService _rendezVousService;

    public TableauDeBordAgenceService(
        IAnnoncesAgenceService annoncesService,
        IRendezVousAgenceService rendezVousService)
    {
        _annoncesService = annoncesService;
        _rendezVousService = rendezVousService;
    }

    /// <summary>
    /// Lit les 4 annonces les plus récentes (avec les indicateurs de l'agence), les 2 prochaines demandes
    /// en attente (avec le nombre total à confirmer) et le nombre de modifications à traiter.
    /// </summary>
    public async Task<TableauDeBordAgence> GetTableauDeBordAsync(string identityUserId, CancellationToken cancellationToken)
    {
        var annonces = await _annoncesService.ListAnnoncesAsync(
            identityUserId,
            new FiltresAnnoncesAgence(
                Tri: TriPlusRecentes,
                Page: 1,
                TaillePage: ReferentielTableauDeBordAgence.NombreDernieresAnnonces),
            cancellationToken);

        var demandes = await _rendezVousService.ListRendezVousAsync(
            identityUserId,
            new FiltresRendezVousAgence(
                Statut: StatutATraiter,
                Page: 1,
                TaillePage: ReferentielTableauDeBordAgence.NombreDemandesATraiter),
            cancellationToken);

        int modifications = await _rendezVousService.CompterModificationsEnAttenteAsync(identityUserId, cancellationToken);

        var compteurs = new CompteursTableauDeBordAgence(
            annonces.Indicateurs.Actives,
            annonces.Indicateurs.Brouillons,
            demandes.Compteurs.ATraiter,
            modifications);

        return new TableauDeBordAgence(compteurs, demandes.RendezVous, annonces.Annonces);
    }
}
