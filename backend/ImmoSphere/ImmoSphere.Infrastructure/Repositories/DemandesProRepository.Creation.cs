using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public sealed partial class DemandesProRepository
{
    public async Task<AgencyRequestStatus> GetStatusAsync(string userId, CancellationToken ct)
    {
        var profile = await _db.Utilisateurs.Where(u => u.IdentityUserId == userId)
            .Select(u => new
            {
                u.Id,
                Agency = u.Agence != null ? u.Agence.Nom :
                    u.AgencesAdministrees.Select(a => a.Agence.Nom).FirstOrDefault()
            }).SingleAsync(ct);

        if (profile.Agency != null) return new(Agency: profile.Agency);

        var pending = await AgencesEnAttente()
            .Where(d => d.UtilisateurId == profile.Id)
            .OrderByDescending(d => d.Id)
            .Select(d => new { d.Id, d.DateDemandeUtc })
            .FirstOrDefaultAsync(ct);

        return new(Reference: pending?.Id, SentAt: pending?.DateDemandeUtc);
    }

    public async Task<AgencyRequestStatus> SubmitAsync(string userId, AgencyRequest request, CancellationToken ct)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        var profileId = await _db.Utilisateurs.Where(u => u.IdentityUserId == userId)
            .Select(u => u.Id).SingleAsync(ct);

        // Sérialise les dépôts concurrents du même agent ou de la même entreprise.
        // Le statut en attente est déduit de l'absence de décision (UC 39).
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(28, {profileId})", ct);
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(29, {int.Parse(request.Bce)})", ct);

        var status = await GetStatusAsync(userId, ct);
        if (status.Agency != null || status.Reference != null) return status;

        var numbers = _db.Agences.Select(a => a.Bce)
            .Concat(AgencesEnAttente().Select(d => d.NumeroBce));
        if (await numbers.AnyAsync(n => n != null &&
            n.ToUpper().Replace("BE", "").Replace(".", "").Replace(" ", "").Replace("-", "") == request.Bce, ct))
            return new(DuplicateBce: true);

        var now = DateTime.UtcNow;
        var entity = new DemandeCreationAgenceEntity
        {
            UtilisateurId = profileId,
            DateDemandeUtc = now,
            ConditionsAccepteesUtc = now,
            Nom = request.Name,
            NumeroBce = request.Bce,
            Rue = request.Street,
            Numero = request.Number,
            CodePostal = request.PostalCode,
            Localite = request.City,
            Email = request.Email,
            Telephone = request.Phone
        };
        _db.DemandesCreationAgence.Add(entity);
        await _db.SaveChangesAsync(ct);

        foreach (var proof in request.Proofs)
        {
            _db.JustificatifsDemandesPro.Add(new JustificatifDemandeProEntity
            {
                TypeDemande = ReglesDemandesPro.CodeTypeCreationAgence,
                Reference = entity.Id.ToString(),
                NomFichier = proof.FileName,
                TypeContenu = proof.ContentType,
                Taille = proof.Content.Length,
                Contenu = proof.Content,
                DateDepotUtc = now
            });
        }
        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(Reference: entity.Id, SentAt: now, EmailSent: false);
    }
}
