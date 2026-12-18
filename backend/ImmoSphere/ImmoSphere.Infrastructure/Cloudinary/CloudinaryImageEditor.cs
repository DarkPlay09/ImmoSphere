using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace ImmoSphere.Infrastructure.Cloudinary;

public sealed record CloudinaryImageTask(
    string TaskId,
    string Status,
    Uri? PreviewUrl,
    DateTimeOffset? ExpiresAt,
    string? Format);

public sealed record CloudinaryPreview(byte[] Content, string ContentType);

public sealed class CloudinaryImageEditor(
    HttpClient httpClient,
    IOptions<CloudinaryOptions> options,
    IBienPhotoRepository photos,
    IPhotoStorage storage,
    ConfigurationAnnonces configuration)
{
    private static readonly JsonSerializerOptions ResponseJson = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public async Task<string?> UploadDraftPhotoAsync(
        string identityUserId,
        int bienId,
        int photoId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);
        string? path = await photos.GetDraftPhotoPathAsync(
            identityUserId, bienId, photoId, cancellationToken);
        if (path is null)
        {
            return null;
        }

        string extension = Path.GetExtension(path).ToLowerInvariant();
        string contentType = extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => throw new InvalidDataException("Format de photo non pris en charge.")
        };

        await using Stream source = storage.OpenRead(path);
        return await UploadAsync(source, extension, contentType, cancellationToken);
    }

    public async Task<string> UploadLocalAsync(byte[] content, string contentType, CancellationToken token)
    {
        string extension = ImageRaster.DetecterExtension(content, contentType)
            ?? throw new InvalidDataException("Format de photo non pris en charge.");
        using var source = new MemoryStream(content);
        return await UploadAsync(source, extension, contentType, token);
    }

    private async Task<string> UploadAsync(Stream source, string extension, string contentType,
        CancellationToken cancellationToken)
    {
        if (source.Length == 0 || source.Length > configuration.TaillePhotoMaximumOctets)
        {
            throw new InvalidDataException("La taille de la photo est invalide.");
        }

        using var form = new MultipartFormDataContent();
        var file = new StreamContent(source);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", $"photo{extension}");
        form.Add(new StringContent("authenticated"), "type");

        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"v1_1/{options.Value.CloudName}/image/upload") { Content = form };
        UploadResponse response = await SendAsync<UploadResponse>(request, cancellationToken);
        return RequiredField(response.AssetId, "asset_id");
    }

    public async Task<string> StartEditAsync(
        string assetId, string prompt, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assetId);
        ArgumentException.ThrowIfNullOrWhiteSpace(prompt);

        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"v2/generate/{options.Value.CloudName}/image_to_image")
        {
            Content = JsonContent.Create(new
            {
                prompt,
                reference_images = new[] { new { source_type = "managed_asset", asset_id = assetId } },
                model = new { id = options.Value.EditModel },
                target = new { target_type = "temporary" },
                @async = true
            })
        };
        TaskResponse response = await SendAsync<TaskResponse>(request, cancellationToken);
        return RequiredField(response.Data?.TaskId, "task_id");
    }

    public async Task<CloudinaryImageTask> GetTaskAsync(
        string taskId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(taskId);
        if (taskId.Length > 256 || !taskId.All(char.IsAsciiHexDigitLower))
        {
            throw new ArgumentException("Identifiant de tâche Cloudinary invalide.", nameof(taskId));
        }

        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"v2/generate/{options.Value.CloudName}/tasks/{taskId}");
        TaskResponse response = await SendAsync<TaskResponse>(request, cancellationToken);
        TaskData? data = response.Data;
        if (data?.TaskId != taskId)
        {
            throw new InvalidDataException("La tâche renvoyée par Cloudinary est inattendue.");
        }

        GeneratedAsset? asset = data?.Result?.Assets?.FirstOrDefault();

        return new CloudinaryImageTask(
            RequiredField(data?.TaskId, "task_id"),
            RequiredField(data?.Status, "status"),
            asset?.Storage?.SecureUrl,
            asset?.Storage?.ExpiresAt,
            asset?.Format);
    }

    public async Task<CloudinaryPreview> DownloadPreviewAsync(
        CloudinaryImageTask task, CancellationToken cancellationToken)
    {
        Uri? url = task.PreviewUrl;
        if (url is null || !url.IsAbsoluteUri || url.Scheme != Uri.UriSchemeHttps
            || !url.IsDefaultPort || url.UserInfo.Length != 0
            || !url.IdnHost.EndsWith(".cloudinary.com", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("URL d’aperçu Cloudinary invalide.");
        }

        string contentType = task.Format?.ToLowerInvariant() switch
        {
            "jpg" or "jpeg" => "image/jpeg",
            "png" => "image/png",
            "webp" => "image/webp",
            _ => throw new InvalidDataException("Format d’aperçu inattendu.")
        };

        // L’en-tête Basic est réservé aux requêtes adressées à l’API de gestion.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using HttpResponseMessage response = await httpClient.SendAsync(
            request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.EnsureSuccessStatusCode();

        long limit = configuration.TaillePhotoMaximumOctets;
        if (response.Content.Headers.ContentLength > limit)
        {
            throw new InvalidDataException("L’aperçu dépasse la taille maximale.");
        }

        await using Stream input = await response.Content.ReadAsStreamAsync(timeout.Token);
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await input.ReadAsync(buffer.AsMemory(), timeout.Token)) > 0)
        {
            if (output.Length + read > limit)
            {
                throw new InvalidDataException("L’aperçu dépasse la taille maximale.");
            }

            output.Write(buffer, 0, read);
        }

        byte[] content = output.ToArray();
        if (ImageRaster.DetecterExtension(content, contentType) is null)
        {
            throw new InvalidDataException("L’aperçu Cloudinary n’est pas une image valide.");
        }

        return new CloudinaryPreview(content, contentType);
    }

    public async Task DeleteSourceAsync(string assetId, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"v1_1/{options.Value.CloudName}/destroy")
        {
            Content = new FormUrlEncodedContent([new("asset_id", assetId)])
        };
        DestroyResponse response = await SendAsync<DestroyResponse>(request, cancellationToken);
        if (response.Result is not ("ok" or "not found"))
        {
            throw new InvalidDataException("Cloudinary n’a pas confirmé le nettoyage de la source.");
        }
    }

    private async Task<T> SendAsync<T>(
        HttpRequestMessage request, CancellationToken cancellationToken) where T : class
    {
        CloudinaryOptions settings = options.Value;
        string credentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{settings.ApiKey}:{settings.ApiSecret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

        using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ResponseJson, cancellationToken)
            ?? throw new InvalidDataException("La réponse Cloudinary est vide.");
    }

    private static string RequiredField(string? value, string field) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new InvalidDataException($"Le champ Cloudinary {field} est manquant.")
            : value;

    private sealed record UploadResponse(string? AssetId);
    private sealed record DestroyResponse(string? Result);
    private sealed record TaskResponse(TaskData? Data);
    private sealed record TaskData(string? TaskId, string? Status, TaskResult? Result);
    private sealed record TaskResult(GeneratedAsset[]? Assets);
    private sealed record GeneratedAsset(string? Format, AssetStorage? Storage);
    private sealed record AssetStorage(Uri? SecureUrl, DateTimeOffset? ExpiresAt);
}
