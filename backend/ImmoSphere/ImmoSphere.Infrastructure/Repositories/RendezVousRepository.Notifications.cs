using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Services.Email;
using ImmoSphere.Infrastructure.Persistence.Entities;

namespace ImmoSphere.Infrastructure.Repositories;

public partial class RendezVousRepository
{
    private void AjouterNotificationModification(
        DemandeModificationRendezVousEntity demande,
        int? destinataireId,
        string? titreBien,
        EmailType type,
        DateTime maintenantUtc)
    {
        var visite = new VisitDetails(demande.RendezVousId, titreBien)
        {
            StartUtc = demande.AncienneDateHeureUtc,
            Duration = demande.AncienneDureeMinutes,
            ProposedUtc = demande.NouvelleDateHeureUtc,
            ProposedDuration = demande.NouvelleDureeMinutes,
            ExpiresUtc = demande.ExpireLeUtc
        };

        _context.NotificationsRendezVous.Add(
            AppointmentEmailQueue.Create(destinataireId, type, visite, maintenantUtc));
    }
}
