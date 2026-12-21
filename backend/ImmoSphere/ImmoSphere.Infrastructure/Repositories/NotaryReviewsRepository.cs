using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Mappers;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Persistance des avis et réponses sur les notaires (M4.2 / D2).
/// Réutilise directement <c>AvisEntity</c> et <c>ReponseAvisEntity</c> sans table ni migration supplémentaire.
/// </summary>
public sealed class NotaryReviewsRepository : INotaryReviewsRepository
{
    private readonly ApplicationDbContext _db;

    public NotaryReviewsRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<NotaryReviewEligibility> GetEligibilityAsync(
        string authorIdentityUserId,
        string notaryIdentityUserId,
        CancellationToken cancellationToken = default)
    {
        var notary = await FindEligibleNotaryAsync(notaryIdentityUserId, cancellationToken);
        if (notary is null)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.NotaryNotFound, "Notaire introuvable.");
        }

        var author = await _db.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == authorIdentityUserId)
            .Select(u => new { u.Id })
            .SingleOrDefaultAsync(cancellationToken);

        if (author is null || author.Id == notary.UserId)
        {
            return new NotaryReviewEligibility(CanReview: false, AlreadyReviewed: false);
        }

        bool alreadyReviewed = await _db.Avis
            .AsNoTracking()
            .AnyAsync(a => a.AuteurId == author.Id && a.UtilisateurEvalueId == notary.UserId, cancellationToken);

        if (alreadyReviewed)
        {
            return new NotaryReviewEligibility(CanReview: false, AlreadyReviewed: true);
        }

        bool hasRelation = await HasEligibleRelationAsync(author.Id, notary.UserId, cancellationToken);
        return new NotaryReviewEligibility(CanReview: hasRelation, AlreadyReviewed: false);
    }

    public async Task<AvisAgence> CreateReviewAsync(
        string authorIdentityUserId,
        string notaryIdentityUserId,
        int rating,
        string comment,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var notary = await FindEligibleNotaryAsync(notaryIdentityUserId, cancellationToken);
        if (notary is null)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.NotaryNotFound, "Notaire introuvable.");
        }

        var author = await _db.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == authorIdentityUserId)
            .Select(u => new { u.Id, u.Prenom, u.Nom })
            .SingleOrDefaultAsync(cancellationToken);

        if (author is null || author.Id == notary.UserId)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.NotEligible, "Vous n'êtes pas éligible pour évaluer ce notaire.");
        }

        bool alreadyReviewed = await _db.Avis
            .AsNoTracking()
            .AnyAsync(a => a.AuteurId == author.Id && a.UtilisateurEvalueId == notary.UserId, cancellationToken);

        if (alreadyReviewed)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.AlreadyReviewed, "Vous avez déjà publié un avis pour ce notaire.");
        }

        if (!await HasEligibleRelationAsync(author.Id, notary.UserId, cancellationToken))
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.NotEligible, "Vous devez avoir une relation confirmée avec ce notaire.");
        }

        var entity = new AvisEntity
        {
            AuteurId = author.Id,
            UtilisateurEvalueId = notary.UserId,
            NbEtoiles = rating,
            Libelle = comment,
            DatePublication = AvisMapper.EnUtc(nowUtc),
        };

        _db.Avis.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return new AvisAgence
        {
            Id = entity.Id,
            NomAuteur = AvisMapper.NomAffiche(author.Prenom, author.Nom),
            Note = rating,
            Commentaire = comment,
            DatePublication = entity.DatePublication,
        };
    }

    public async Task<ReponseAvis> PublishReplyAsync(
        string notaryIdentityUserId,
        int avisId,
        string text,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var notaryUser = await RequireNotaryUserAsync(notaryIdentityUserId, cancellationToken);
        await RequireOwnedReviewAsync(notaryUser.Id, avisId, cancellationToken);

        bool alreadyAnswered = await _db.ReponsesAvis
            .AsNoTracking()
            .AnyAsync(r => r.AvisId == avisId, cancellationToken);

        if (alreadyAnswered)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.AlreadyAnswered, "Une réponse existe déjà pour cet avis.");
        }

        var entity = new ReponseAvisEntity
        {
            AvisId = avisId,
            AuteurId = notaryUser.Id,
            Texte = text,
            DatePublication = AvisMapper.EnUtc(nowUtc),
        };

        _db.ReponsesAvis.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return new ReponseAvis(entity.Texte, notaryUser.FullName, entity.DatePublication, entity.DateModification);
    }

    public async Task<ReponseAvis> UpdateReplyAsync(
        string notaryIdentityUserId,
        int avisId,
        string text,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var notaryUser = await RequireNotaryUserAsync(notaryIdentityUserId, cancellationToken);
        await RequireOwnedReviewAsync(notaryUser.Id, avisId, cancellationToken);

        var reply = await _db.ReponsesAvis
            .SingleOrDefaultAsync(r => r.AvisId == avisId, cancellationToken);

        if (reply is null)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.ReplyNotFound, "Aucune réponse à modifier pour cet avis.");
        }

        reply.Texte = text;
        reply.DateModification = AvisMapper.EnUtc(nowUtc);
        await _db.SaveChangesAsync(cancellationToken);

        return new ReponseAvis(reply.Texte, notaryUser.FullName, AvisMapper.EnUtc(reply.DatePublication), reply.DateModification);
    }

    private Task<NotaryIdentityProjection?> FindEligibleNotaryAsync(
        string notaryIdentityUserId,
        CancellationToken cancellationToken) =>
        NotariesRepository.EligibleNotaries(_db)
            .Where(n => n.User.IdentityUserId == notaryIdentityUserId)
            .Select(n => new NotaryIdentityProjection(n.UserId))
            .SingleOrDefaultAsync(cancellationToken);

    private async Task<bool> HasEligibleRelationAsync(
        int authorUserId,
        int notaryUserId,
        CancellationToken cancellationToken)
    {
        bool acceptedAssociation = await _db.NotaryAssociations
            .AsNoTracking()
            .AnyAsync(
                a => a.UtilisateurId == authorUserId
                    && a.NotaryId == notaryUserId
                    && a.StatusId == NotaryAssociationStatuses.Accepted,
                cancellationToken);

        if (acceptedAssociation)
        {
            return true;
        }

        return await _db.Ventes
            .AsNoTracking()
            .AnyAsync(v => v.AcheteurId == authorUserId && v.VendeurId == notaryUserId, cancellationToken);
    }

    private async Task<(int Id, string FullName)> RequireNotaryUserAsync(string identityUserId, CancellationToken cancellationToken)
    {
        bool hasNotaryRole = await _db.UserRoles
            .AsNoTracking()
            .AnyAsync(
                ur => ur.UserId == identityUserId
                    && _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.Notaire),
                cancellationToken);

        if (!hasNotaryRole)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.NotaryRequired, "Action réservée au notaire.");
        }

        var user = await _db.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => new { u.Id, u.Prenom, u.Nom })
            .SingleOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.NotaryRequired, "Profil notaire introuvable.");
        }

        return (user.Id, $"{user.Prenom} {user.Nom}".Trim());
    }

    private async Task RequireOwnedReviewAsync(int notaryUserId, int avisId, CancellationToken cancellationToken)
    {
        bool owned = await _db.Avis
            .AsNoTracking()
            .AnyAsync(a => a.Id == avisId && a.UtilisateurEvalueId == notaryUserId && a.NbEtoiles != null, cancellationToken);

        if (!owned)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.ReviewNotFound, "Avis introuvable pour ce notaire.");
        }
    }

    private sealed record NotaryIdentityProjection(int UserId);
}
