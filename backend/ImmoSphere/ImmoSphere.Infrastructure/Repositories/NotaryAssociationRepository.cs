using System.Globalization;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Exceptions.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Configurations;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ImmoSphere.Infrastructure.Repositories;

public class NotaryAssociationRepository : INotaryAssociationRepository
{
    private readonly ApplicationDbContext _context;

    public NotaryAssociationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    private async Task<int> GetVerifiedNotaryIdAsync(string identityUserId)
    {
        // L'identifiant du compte connecté est différent de la clé primaire du notaire.
        var notaryId = await _context.Notaries.AsNoTracking()
            .Where(n => n.User.IdentityUserId == identityUserId
                && n.IsVerified
                && _context.UserRoles.Any(ur => ur.UserId == identityUserId
                    && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.Notaire)))
            .Select(n => (int?)n.UserId)
            .SingleOrDefaultAsync();

        if (notaryId is null)
            throw new UnauthorizedAccessException("Aucun profil notaire associé à ce compte.");

        return notaryId.Value;
    }

    public async Task<IReadOnlyList<NotaryAssociationRequestSummary>> GetReceivedRequestsAsync(string identityUserId)
    {
        var notaryId = await GetVerifiedNotaryIdAsync(identityUserId);
        return await GetSummariesAsync(notaryId);
    }

    private async Task<IReadOnlyList<NotaryAssociationRequestSummary>> GetSummariesAsync(int notaryId, Guid? requestId = null)
    {
        // Ne récupérer que les informations nécessaires aux cartes de demandes.
        var requests = await _context.NotaryAssociations.AsNoTracking()
            .Where(r => r.NotaryId == notaryId && (!requestId.HasValue || r.Id == requestId.Value))
            .OrderByDescending(r => r.SubmittedAtUtc)
            .ThenBy(r => r.Id)
            .Select(r => new
            {
                r.Id,
                r.StatusId,
                r.SubmittedAtUtc,
                ClientId = r.Utilisateur.IdentityUserId,
                r.Utilisateur.Prenom,
                r.Utilisateur.Nom,
                r.Utilisateur.PhotoProfil,
                r.BienId,
                r.Bien.Titre,
                r.Bien.Localite,
                r.Bien.CodePostal,
                LocationLabel = r.Bien.EstAdresseConfidentielle == true
                    || r.Bien.StatutPublication != StatutAnnonce.Publiee ? null : r.Bien.Rue,
                r.Bien.Prix,
                Peb = r.Bien.PebBien == null ? null : r.Bien.PebBien.Libelle,
                r.Bien.ConsEnergie,
                Transaction = r.Bien.TypeTransaction.Libelle,
                ImageUrl = r.Bien.Images.OrderBy(i => i.Ordre).ThenBy(i => i.Id)
                    .Select(i => i.Chemin).FirstOrDefault()
            })
            .ToListAsync();

        return requests.Select(r =>
        {
            var bienId = r.BienId.ToString(CultureInfo.InvariantCulture);
            return new NotaryAssociationRequestSummary(
                r.Id, r.Id.ToString(), r.StatusId switch
                {
                    NotaryAssociationStatuses.Pending => "pending",
                    NotaryAssociationStatuses.Accepted => "accepted",
                    NotaryAssociationStatuses.Refused => "refused",
                    NotaryAssociationStatuses.Expired => "expired",
                    _ => throw new InvalidOperationException("Statut d’association inconnu.")
                },
                r.Transaction.Contains("Location", StringComparison.OrdinalIgnoreCase) ? "rental" : "purchase", r.SubmittedAtUtc,
                new NotaryAssociationClient(r.ClientId, r.Prenom, r.Nom, r.PhotoProfil),
                new NotaryAssociationProperty(bienId,
                    string.IsNullOrWhiteSpace(r.Titre) ? $"Bien #{bienId}" : r.Titre,
                    r.Localite ?? string.Empty, r.CodePostal, r.LocationLabel,
                    r.ImageUrl, r.Prix, bienId, ClassePerformanceEnergetique.Calculer(
                        null,
                        r.ConsEnergie is decimal consommation ? (double)consommation : null,
                        r.Peb,
                        r.CodePostal)));
        }).ToList();
    }

    public async Task<NotaryAssociationRequestDetail> GetRequestDetailAsync(string identityUserId, Guid requestId)
    {
        var notaryId = await GetVerifiedNotaryIdAsync(identityUserId);
        var summary = (await GetSummariesAsync(notaryId, requestId)).SingleOrDefault();
        if (summary is null)
            throw new KeyNotFoundException("Demande d'association introuvable.");

        var details = await _context.NotaryAssociations.AsNoTracking()
            .Where(r => r.NotaryId == notaryId && r.Id == requestId)
            .Select(r => new
            {
                r.Message,
                Email = r.Utilisateur.IdentityUser.Email,
                Phone = r.Utilisateur.Telephone ?? r.Utilisateur.IdentityUser.PhoneNumber,
                r.Bien.NbChambres,
                r.Bien.SurfaceHab,
                r.Bien.ConsEnergie,
                AgencyId = r.Bien.Annonceur.AgenceId,
                AgencyName = r.Bien.Annonceur.Agence == null ? null : r.Bien.Annonceur.Agence.Nom,
                AgencyLogo = r.Bien.Annonceur.Agence == null ? null : r.Bien.Annonceur.Agence.Logo,
                AgentName = r.Bien.Annonceur.Prenom + " " + r.Bien.Annonceur.Nom
            })
            .SingleOrDefaultAsync();
        if (details is null)
            throw new KeyNotFoundException("Demande d'association introuvable.");

        var client = summary.Client;
        var property = summary.Property;
        var agency = details.AgencyId.HasValue && details.AgencyName is not null
            ? new NotaryAssociationAgency(details.AgencyId.Value.ToString(CultureInfo.InvariantCulture),
                details.AgencyName, details.AgencyLogo, details.AgentName.Trim(), null)
            : null;
        return new NotaryAssociationRequestDetail(summary.Id, summary.Reference, summary.Status,
            summary.TransactionType, summary.ReceivedAt,
            new NotaryAssociationClientDetail(client.Id, client.FirstName, client.LastName, client.AvatarUrl,
                details.Email, details.Phone, null),
            new NotaryAssociationPropertyDetail(property.Id, property.Title, property.City, property.PostalCode,
                property.LocationLabel, property.ImageUrl, property.Price, property.Reference, property.Peb,
                details.NbChambres, details.SurfaceHab, details.ConsEnergie, agency),
            null, string.IsNullOrWhiteSpace(details.Message) ? null : new NotaryAssociationMessage(details.Message, summary.ReceivedAt));
    }

    public async Task UpdateStatusAsync(string identityUserId, Guid requestId, int statusId)
    {
        if (statusId != NotaryAssociationStatuses.Accepted && statusId != NotaryAssociationStatuses.Refused)
            throw new ArgumentException("Décision invalide.");

        var notaryId = await GetVerifiedNotaryIdAsync(identityUserId);
        var request = await _context.NotaryAssociations
            .SingleOrDefaultAsync(r => r.Id == requestId && r.NotaryId == notaryId);
        if (request is null)
            throw new KeyNotFoundException("Demande d'association introuvable.");
        if (request.StatusId != NotaryAssociationStatuses.Pending)
            throw new NotaryAssociationAlreadyProcessedException();

        request.StatusId = statusId;
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Le statut a changé entre la lecture et la sauvegarde.
            _context.Entry(request).State = EntityState.Detached;
            throw new NotaryAssociationAlreadyProcessedException();
        }
    }

    public async Task<NotaryAssociationReceipt> CreateAsync(string identityUserId, string notaryId,
        int bienId, string? message)
    {
        var user = await _context.Utilisateurs.AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => new { u.Id, u.IdentityUser.Email })
            .SingleOrDefaultAsync();
        if (user is null || string.IsNullOrWhiteSpace(user.Email))
            throw new UnauthorizedAccessException("Aucun profil utilisateur avec une adresse e-mail valide.");

        var notary = await NotariesRepository.EligibleNotaries(_context)
            .Include(n => n.User)
            .SingleOrDefaultAsync(n => n.User.IdentityUserId == notaryId);
        if (notary is null)
            throw new KeyNotFoundException("Notaire vérifié introuvable.");

        var bien = await _context.Biens.AsNoTracking()
            .SingleOrDefaultAsync(b => b.Id == bienId && b.StatutPublication == StatutAnnonce.Publiee);
        if (bien is null)
            throw new KeyNotFoundException("Bien publié introuvable.");

        if (!await _context.Favoris.AnyAsync(f => f.UtilisateurId == user.Id && f.BienId == bienId))
            throw new UnauthorizedAccessException("Ce bien ne figure pas dans vos favoris.");

        var active = await FindActiveAsync(user.Id, bienId);
        if (active is not null)
            return ExistingReceipt(active, notary, bien, message);

        var request = new NotaryAssociationEntity
        {
            Id = Guid.NewGuid(),
            UtilisateurId = user.Id,
            NotaryId = notary.UserId,
            BienId = bienId,
            Message = message,
            StatusId = NotaryAssociationStatuses.Pending,
            SubmittedAtUtc = DateTime.UtcNow
        };
        _context.NotaryAssociations.Add(request);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: NotaryAssociationConfiguration.ActiveIndex
            })
        {
            // Deux envois simultanés : l'index protège la base contre les doublons.
            _context.Entry(request).State = EntityState.Detached;
            active = await FindActiveAsync(user.Id, bienId);
            if (active is null)
                throw new NotaryAssociationConflictException();
            return ExistingReceipt(active, notary, bien, message);
        }

        return ToReceipt(request, notary, bien);
    }

    private Task<NotaryAssociationEntity?> FindActiveAsync(int userId, int bienId)
    {
        return _context.NotaryAssociations.AsNoTracking().SingleOrDefaultAsync(r =>
            r.UtilisateurId == userId && r.BienId == bienId && (r.StatusId == NotaryAssociationStatuses.Pending ||
                r.StatusId == NotaryAssociationStatuses.Accepted));
    }

    private static NotaryAssociationReceipt ExistingReceipt(NotaryAssociationEntity request,
        NotaryEntity notary, BienEntity bien, string? message)
    {
        // Une nouvelle tentative identique retourne le reçu initial sans créer de doublon.
        if (request.StatusId != NotaryAssociationStatuses.Pending ||
            request.NotaryId != notary.UserId || request.Message != message)
            throw new NotaryAssociationConflictException();
        return ToReceipt(request, notary, bien);
    }

    private static NotaryAssociationReceipt ToReceipt(NotaryAssociationEntity request,
        NotaryEntity notary, BienEntity bien)
    {
        var location = $"{bien.CodePostal} {bien.Localite}".Trim();
        return new NotaryAssociationReceipt(request.Id, notary.User.IdentityUserId,
            bien.Id.ToString(CultureInfo.InvariantCulture),
            $"{notary.User.Prenom} {notary.User.Nom}".Trim(), null,
            string.IsNullOrWhiteSpace(bien.Titre) ? $"Bien #{bien.Id}" : bien.Titre,
            string.IsNullOrWhiteSpace(location) ? null : location,
            request.SubmittedAtUtc, "pending");
    }
}
