using System.Net;
using System.Text.Json;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Infrastructure.Cloudinary;

public sealed record SuiviRetouchePhotoIa(
    Guid Id, StatutRetouchePhotoIa Statut, DateTimeOffset? ApercuExpireLeUtc, int? PhotoAccepteeId);

public sealed class RetouchePhotoIaException(HttpStatusCode status, string code, string message)
    : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
    public string Code { get; } = code;
}

public sealed class RetouchePhotoIaService(
    ApplicationDbContext db,
    CloudinaryImageEditor cloudinary,
    IBienPhotoService photos,
    IPhotoStorage storage,
    TimeProvider clock,
    ILogger<RetouchePhotoIaService> logger)
{
    public async Task<SuiviRetouchePhotoIa> StartAsync(
        string identity, int bienId, int photoId, string prompt, CancellationToken cancellationToken)
    {
        var biensModifiables = DroitsBienQuery.BiensModifiables(db, identity).Select(b => b.Id);
        bool sourceExiste = await db.Images.AsNoTracking().AnyAsync(photo => photo.Id == photoId
            && photo.BienId == bienId && photo.Bien != null
            && (photo.Bien.StatutPublication == StatutAnnonce.Brouillon
                || photo.Bien.StatutPublication == StatutAnnonce.Publiee)
            && biensModifiables.Contains(bienId), cancellationToken);
        if (!sourceExiste)
        {
            throw Introuvable();
        }

        var retouche = new RetouchePhotoIaEntity
        {
            PhotoSourceId = photoId,
            CreeLeUtc = clock.GetUtcNow()
        };
        db.RetouchesPhotoIa.Add(retouche);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            retouche.CloudinaryAssetSourceId = await cloudinary.UploadDraftPhotoAsync(
                identity, bienId, photoId, cancellationToken) ?? throw Introuvable();
            await db.SaveChangesAsync(CancellationToken.None);

            retouche.CloudinaryTacheId = await cloudinary.StartEditAsync(
                retouche.CloudinaryAssetSourceId, Prompt(prompt), cancellationToken);
            await db.SaveChangesAsync(CancellationToken.None);
            return ToSuivi(retouche);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or JsonException
            or OperationCanceledException or RetouchePhotoIaException
            or Microsoft.Extensions.Options.OptionsValidationException)
        {
            retouche.Statut = StatutRetouchePhotoIa.Echouee;
            await db.SaveChangesAsync(CancellationToken.None);
            // Une réponse 4xx de la génération confirme que Cloudinary n’a pas lancé cette tâche.
            if (ex is HttpRequestException { StatusCode: >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError })
            {
                await NettoyerSourceAsync(retouche, CancellationToken.None);
            }

            throw;
        }
    }

    private static string Prompt(string prompt) => $"""
        {prompt.Trim()}

        Garde le cadrage et la perspective. Préserve l’architecture et les éléments fixes du bien :
        murs, ouvertures, portes, fenêtres, volumes et cheminée. Limite les changements à la décoration.
        """;

    public async Task<CloudinaryPreview> GenerateLocalAsync(byte[] content, string contentType,
        string prompt, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        var token = timeout.Token;
        var asset = await cloudinary.UploadLocalAsync(content, contentType, token);
        try
        {
            var id = await cloudinary.StartEditAsync(asset, Prompt(prompt), token);
            while (true)
            {
                var task = await cloudinary.GetTaskAsync(id, token);
                if (task.Status == "completed") return await cloudinary.DownloadPreviewAsync(task, token);
                if (task.Status is not ("pending" or "processing"))
                    throw new InvalidDataException("La génération a échoué.");
                await Task.Delay(1800, token);
            }
        }
        finally
        {
            try { await cloudinary.DeleteSourceAsync(asset, CancellationToken.None); }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidDataException or JsonException)
            {
                logger.LogWarning(ex, "Suppression de la source temporaire IA impossible : {Asset}", asset);
            }
        }
    }

    public async Task<SuiviRetouchePhotoIa> GetAsync(
        string identity, int bienId, int photoId, Guid id, CancellationToken cancellationToken)
    {
        RetouchePhotoIaEntity retouche = await GetOwnedAsync(identity, bienId, photoId, id, cancellationToken);
        if (retouche.CloudinaryTacheId is not null &&
            retouche.Statut is StatutRetouchePhotoIa.EnAttente or StatutRetouchePhotoIa.EnCours)
        {
            CloudinaryImageTask task = await cloudinary.GetTaskAsync(retouche.CloudinaryTacheId, cancellationToken);
            StatutRetouchePhotoIa statut = task.Status switch
            {
                "pending" => StatutRetouchePhotoIa.EnAttente,
                "processing" => StatutRetouchePhotoIa.EnCours,
                "completed" => StatutRetouchePhotoIa.Terminee,
                "failed" => StatutRetouchePhotoIa.Echouee,
                _ => throw new InvalidDataException("État de tâche Cloudinary inconnu.")
            };
            DateTimeOffset? expiration = task.ExpiresAt?.ToUniversalTime();
            await db.RetouchesPhotoIa.Where(r => r.Id == id && (r.Statut == StatutRetouchePhotoIa.EnAttente
                || (r.Statut == StatutRetouchePhotoIa.EnCours && statut != StatutRetouchePhotoIa.EnAttente)))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(r => r.Statut, statut)
                    .SetProperty(r => r.ApercuExpireLeUtc, expiration), cancellationToken);
            retouche = await GetOwnedAsync(identity, bienId, photoId, id, cancellationToken);
        }

        if (retouche.CloudinaryTacheId is not null &&
            retouche.Statut is StatutRetouchePhotoIa.Terminee or StatutRetouchePhotoIa.Echouee or StatutRetouchePhotoIa.Acceptee)
        {
            await NettoyerSourceAsync(retouche, cancellationToken);
        }

        return ToSuivi(retouche);
    }

    public async Task<CloudinaryPreview> GetPreviewAsync(
        string identity, int bienId, int photoId, Guid id, CancellationToken cancellationToken)
    {
        var retouche = await GetOwnedAsync(identity, bienId, photoId, id, cancellationToken);
        return await TelechargerApercuAsync(retouche, cancellationToken);
    }

    public async Task<PhotoBrouillon> AcceptAsync(
        string identity, int bienId, int photoId, Guid id, CancellationToken cancellationToken)
    {
        var retouche = await GetOwnedAsync(identity, bienId, photoId, id, cancellationToken);
        if (PhotoDejaAcceptee(retouche) is { } existing)
        {
            return existing;
        }

        CloudinaryPreview preview = await TelechargerApercuAsync(retouche, cancellationToken);
        return await SavePreviewAsync(identity, bienId, photoId, id, preview, false, cancellationToken);
    }

    public Task<PhotoBrouillon> AcceptLocalAsync(string identity, int bienId, int photoId, Guid id,
        CloudinaryPreview preview, CancellationToken token) =>
        SavePreviewAsync(identity, bienId, photoId, id, preview, true, token);

    private async Task<PhotoBrouillon> SavePreviewAsync(string identity, int bienId, int photoId,
        Guid id, CloudinaryPreview preview, bool local, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Sérialise les acceptations d’un même bien avant de revérifier l’état.
        await db.Database.SqlQuery<int>(
            $"SELECT id_bien AS \"Value\" FROM bien WHERE id_bien = {bienId} FOR NO KEY UPDATE")
            .ToListAsync(cancellationToken);
        await db.Database.SqlQuery<int>(
            $"SELECT id_image AS \"Value\" FROM image WHERE id_image = {photoId} AND id_bien = {bienId} FOR KEY SHARE")
            .ToListAsync(cancellationToken);
        RetouchePhotoIaEntity retouche;
        if (local && !await db.RetouchesPhotoIa.AnyAsync(r => r.Id == id, cancellationToken))
        {
            var biensModifiables = DroitsBienQuery.BiensModifiables(db, identity).Select(b => b.Id);
            var source = await db.Images.SingleOrDefaultAsync(i => i.Id == photoId && i.BienId == bienId
                && i.Bien != null && (i.Bien.StatutPublication == StatutAnnonce.Brouillon
                    || i.Bien.StatutPublication == StatutAnnonce.Publiee)
                && biensModifiables.Contains(bienId), cancellationToken) ?? throw Introuvable();
            retouche = new() { Id = id, PhotoSource = source, CreeLeUtc = clock.GetUtcNow() };
            db.RetouchesPhotoIa.Add(retouche);
        }
        else
        {
            retouche = await GetOwnedAsync(identity, bienId, photoId, id, cancellationToken, tracked: true);
        }
        if (PhotoDejaAcceptee(retouche) is { } accepted)
        {
            return accepted;
        }

        if (!local) VerifierApercu(retouche);
        string texteSource = retouche.PhotoSource!.TexteAlternatif;
        string texteAlternatif = string.IsNullOrWhiteSpace(texteSource)
            ? "Mise en scène virtuelle"
            : $"Mise en scène virtuelle — {texteSource}";
        ResultatAjoutPhotoBrouillon result = await photos.AddAsync(identity, bienId, preview.Content,
            preview.ContentType, texteAlternatif, cancellationToken, estRetoucheeParIa: true);
        PhotoBrouillon nouvelle = result.Statut switch
        {
            StatutAjoutPhotoBrouillon.Ajoutee when result.Photo is not null => result.Photo,
            StatutAjoutPhotoBrouillon.BrouillonIntrouvable => throw Introuvable(),
            _ => throw new InvalidDataException("Impossible d’enregistrer l’aperçu en tant que photo.")
        };

        List<ImageEntity> images = await db.Images
            .Where(image => image.BienId == bienId)
            .OrderBy(image => image.Ordre)
            .ThenBy(image => image.Id)
            .ToListAsync(cancellationToken);
        ImageEntity imageAjoutee = images.Single(image => image.Id == nouvelle.Id);
        images.Remove(imageAjoutee);
        int sourceIndex = images.FindIndex(image => image.Id == photoId);
        int insertionIndex = sourceIndex + 1;
        images.Insert(insertionIndex, imageAjoutee);
        for (int ordre = 0; ordre < images.Count; ordre++)
        {
            images[ordre].Ordre = ordre;
        }
        nouvelle = nouvelle with { Ordre = insertionIndex };

        retouche.PhotoAccepteeId = nouvelle.Id;
        retouche.Statut = StatutRetouchePhotoIa.Acceptee;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(nouvelle.Chemin, CancellationToken.None);
            throw;
        }

        await transaction.CommitAsync(CancellationToken.None);
        return nouvelle;
    }

    private async Task<RetouchePhotoIaEntity> GetOwnedAsync(
        string identity, int bienId, int photoId, Guid id, CancellationToken cancellationToken,
        bool tracked = false)
    {
        var biensModifiables = DroitsBienQuery.BiensModifiables(db, identity).Select(b => b.Id);
        var query = db.RetouchesPhotoIa.Include(r => r.PhotoSource).Include(r => r.PhotoAcceptee)
            .Where(r => r.Id == id && r.PhotoSourceId == photoId && r.PhotoSource != null
                && r.PhotoSource.BienId == bienId && r.PhotoSource.Bien != null
                && (r.PhotoSource.Bien.StatutPublication == StatutAnnonce.Brouillon
                    || r.PhotoSource.Bien.StatutPublication == StatutAnnonce.Publiee)
                && biensModifiables.Contains(bienId));
        return await (tracked ? query : query.AsNoTracking()).SingleOrDefaultAsync(cancellationToken)
            ?? throw Introuvable();
    }

    private async Task<CloudinaryPreview> TelechargerApercuAsync(
        RetouchePhotoIaEntity retouche, CancellationToken cancellationToken)
    {
        VerifierApercu(retouche);
        var task = await cloudinary.GetTaskAsync(retouche.CloudinaryTacheId!, cancellationToken);
        if (task.Status != "completed" || task.ExpiresAt is null || task.ExpiresAt <= clock.GetUtcNow())
        {
            throw ApercuExpire();
        }

        return await cloudinary.DownloadPreviewAsync(task, cancellationToken);
    }

    private void VerifierApercu(RetouchePhotoIaEntity retouche)
    {
        if (retouche.Statut != StatutRetouchePhotoIa.Terminee || retouche.CloudinaryTacheId is null)
        {
            throw new RetouchePhotoIaException(HttpStatusCode.Conflict, "preview_unavailable",
                "Aucun aperçu prêt à être utilisé.");
        }

        if (retouche.ApercuExpireLeUtc is null || retouche.ApercuExpireLeUtc <= clock.GetUtcNow())
        {
            throw ApercuExpire();
        }
    }

    private async Task NettoyerSourceAsync(RetouchePhotoIaEntity retouche, CancellationToken cancellationToken)
    {
        if (retouche.CloudinaryAssetSourceId is not { } assetId)
        {
            return;
        }

        try
        {
            await cloudinary.DeleteSourceAsync(assetId, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or JsonException
            || ex is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Nettoyage Cloudinary à réessayer pour la retouche {RetoucheId}.", retouche.Id);
            return;
        }

        await db.RetouchesPhotoIa.Where(r => r.Id == retouche.Id && r.CloudinaryAssetSourceId == assetId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.CloudinaryAssetSourceId, (string?)null),
                cancellationToken);
    }

    private static PhotoBrouillon? PhotoDejaAcceptee(RetouchePhotoIaEntity retouche)
    {
        if (retouche.Statut != StatutRetouchePhotoIa.Acceptee)
        {
            return null;
        }

        ImageEntity photo = retouche.PhotoAcceptee ?? throw new RetouchePhotoIaException(
            HttpStatusCode.Gone, "accepted_photo_deleted", "La variante acceptée a été supprimée.");
        return new PhotoBrouillon(photo.Id, photo.Chemin, photo.Ordre, photo.TexteAlternatif, photo.EstRetoucheeParIa);
    }

    private static SuiviRetouchePhotoIa ToSuivi(RetouchePhotoIaEntity retouche) =>
        new(retouche.Id, retouche.Statut, retouche.ApercuExpireLeUtc, retouche.PhotoAccepteeId);

    private static RetouchePhotoIaException Introuvable() => new(HttpStatusCode.NotFound,
        "draft_photo_or_edit_not_found", "La photo ou la retouche de cette annonce est introuvable.");

    private static RetouchePhotoIaException ApercuExpire() => new(HttpStatusCode.Gone,
        "preview_expired", "L’aperçu a expiré. Lance une nouvelle génération.");
}
