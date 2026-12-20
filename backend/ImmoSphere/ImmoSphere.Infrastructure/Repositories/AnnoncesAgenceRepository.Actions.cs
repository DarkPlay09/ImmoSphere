using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public sealed partial class AnnoncesAgenceRepository
{
    public async Task<StatutReattributionAnnonceAgence> ReattribuerAgentAsync(
        int agenceId,
        int bienId,
        int nouvelAgentId,
        CancellationToken cancellationToken)
    {
        var agentsIds = AgentsAgenceQuery.Agents(_db, agenceId).Select(u => u.Id);

        var bien = await _db.Biens
            .Where(b => b.Id == bienId && agentsIds.Contains(b.AnnonceurId))
            .SingleOrDefaultAsync(cancellationToken);

        if (bien is null)
        {
            return StatutReattributionAnnonceAgence.AnnonceIntrouvable;
        }

        var cible = await AgentsAgenceQuery.Agents(_db, agenceId)
            .AsNoTracking()
            .Where(u => u.Id == nouvelAgentId)
            .Select(u => new { u.Id, u.IdentityUser.EmailConfirmed })
            .SingleOrDefaultAsync(cancellationToken);

        if (cible is null)
        {
            return StatutReattributionAnnonceAgence.AgentHorsAgence;
        }

        if (!cible.EmailConfirmed)
        {
            return StatutReattributionAnnonceAgence.AgentInactif;
        }

        int ancienAgentId = bien.AnnonceurId;
        if (ancienAgentId == nouvelAgentId)
        {
            return StatutReattributionAnnonceAgence.Reattribuee;
        }

        await using var transaction = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        bien.AnnonceurId = nouvelAgentId;

        // Les rendez-vous et créneaux pointent vers le bien (et suivent donc le nouvel annonceur).
        // On met aussi à jour les demandes de modification en attente et notifications non envoyées
        // qui référencent encore l'ancien agent afin d'éviter tout blocage.
        await ReassignerDemandesModificationEnAttenteAsync(bienId, ancienAgentId, nouvelAgentId, cancellationToken);
        await ReassignerNotificationsNonEnvoyeesAsync(bienId, ancienAgentId, nouvelAgentId, cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return StatutReattributionAnnonceAgence.Reattribuee;
    }

    private async Task ReassignerDemandesModificationEnAttenteAsync(
        int bienId,
        int ancienAgentId,
        int nouvelAgentId,
        CancellationToken cancellationToken)
    {
        var demandes = await _db.DemandesModificationRendezVous
            .Where(d => d.RendezVous.BienId == bienId
                && d.Statut == StatutDemandeModificationRendezVous.EnAttente
                && (d.DestinataireId == ancienAgentId || d.InitiateurId == ancienAgentId))
            .ToListAsync(cancellationToken);

        foreach (var demande in demandes)
        {
            if (demande.DestinataireId == ancienAgentId)
            {
                demande.DestinataireId = nouvelAgentId;
            }

            if (demande.InitiateurId == ancienAgentId)
            {
                demande.InitiateurId = nouvelAgentId;
            }
        }
    }

    private async Task ReassignerNotificationsNonEnvoyeesAsync(
        int bienId,
        int ancienAgentId,
        int nouvelAgentId,
        CancellationToken cancellationToken)
    {
        var rendezVousIds = _db.RendezVous
            .Where(r => r.BienId == bienId)
            .Select(r => r.Id);

        var notifications = await _db.NotificationsRendezVous
            .Where(n => rendezVousIds.Contains(n.RendezVousId)
                && n.EnvoyeLeUtc == null
                && n.DestinataireId == ancienAgentId)
            .ToListAsync(cancellationToken);

        foreach (var notification in notifications)
        {
            notification.DestinataireId = nouvelAgentId;
        }
    }

    public async Task<StatutAnnulationVenteAgence> AnnulerVenteAsync(
        int agenceId,
        int bienId,
        int? auteurId,
        DateTime maintenantUtc,
        CancellationToken cancellationToken)
    {
        var agentsIds = AgentsAgenceQuery.Agents(_db, agenceId).Select(u => u.Id);

        var bien = await _db.Biens
            .Include(b => b.EtatVente)
            .Where(b => b.Id == bienId && agentsIds.Contains(b.AnnonceurId))
            .SingleOrDefaultAsync(cancellationToken);

        if (bien is null)
        {
            return StatutAnnulationVenteAgence.AnnonceIntrouvable;
        }

        if (bien.EtatVente?.Libelle != EtatsCommerciauxBien.Vendu)
        {
            return StatutAnnulationVenteAgence.BienNonVendu;
        }

        var etatDisponible = await _db.EtatsVente
            .SingleOrDefaultAsync(e => e.Libelle == EtatsCommerciauxBien.Disponible, cancellationToken);

        if (etatDisponible is null)
        {
            return StatutAnnulationVenteAgence.EtatReferenceIntrouvable;
        }

        var ancienneDateFinOption = bien.DateFinOption;

        // Décision D1 : le bien repasse à « Disponible » (affiché « À vendre ») ;
        // les données, photos, ventes historiques et avis ne sont pas supprimés.
        bien.EtatVenteId = etatDisponible.Id;
        bien.EtatVente = etatDisponible;
        bien.DateFinOption = null;
        bien.EtatCommercialModifieLeUtc = maintenantUtc;

        if (auteurId is int idAuteur)
        {
            _db.HistoriquesEtatsCommerciauxBiens.Add(new HistoriqueEtatCommercialBienEntity
            {
                BienId = bien.Id,
                AuteurId = idAuteur,
                AncienEtat = EtatsCommerciauxBien.Vendu,
                NouvelEtat = EtatsCommerciauxBien.Disponible,
                AncienneDateFinOption = ancienneDateFinOption,
                NouvelleDateFinOption = null,
                ModifieLeUtc = maintenantUtc,
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        return StatutAnnulationVenteAgence.Annulee;
    }
}
