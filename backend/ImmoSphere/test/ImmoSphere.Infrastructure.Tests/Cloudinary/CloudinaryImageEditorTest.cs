using System.Net;
using System.Text;
using System.Text.Json;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Cloudinary;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ImmoSphere.Infrastructure.Tests.Cloudinary;

[TestClass]
public sealed class CloudinaryImageEditorTest
{
    [TestMethod]
    [DataRow(StatutAnnonce.Brouillon)]
    [DataRow(StatutAnnonce.Publiee)]
    public async Task EditUsesAuthenticatedUploadAndReadsTheTemporaryResult(StatutAnnonce statut)
    {
        await using var db = await CreateDatabaseAsync(statut);
        using var handler = new CloudinaryHandler();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.cloudinary.com/") };
        var editor = CreateEditor(db, http);
        CancellationToken cancellationToken = TestContext.CancellationTokenSource.Token;

        string? assetId = await editor.UploadDraftPhotoAsync("proprietaire", 12, 7, cancellationToken);
        Assert.AreEqual("source-id", assetId);
        string taskId = await editor.StartEditAsync(assetId!, "Ajoute un canapé.", cancellationToken);
        CloudinaryImageTask task = await editor.GetTaskAsync(taskId, cancellationToken);

        Assert.AreEqual("completed", task.Status);
        Assert.AreEqual("https://res.cloudinary.com/demo/apercu.png", task.PreviewUrl?.AbsoluteUri);
        Assert.AreEqual(DateTimeOffset.Parse("2026-12-05T13:00:00Z"), task.ExpiresAt);
        Assert.AreEqual("png", task.Format);
        Assert.AreEqual(3, handler.RequestCount);
    }

    [TestMethod]
    [DataRow("autre-annonceur", 12, 7, StatutAnnonce.Brouillon)]
    [DataRow("proprietaire", 25, 7, StatutAnnonce.Brouillon)]
    [DataRow("proprietaire", 12, 8, StatutAnnonce.Brouillon)]
    [DataRow("autre-annonceur", 12, 7, StatutAnnonce.Publiee)]
    [DataRow("proprietaire", 12, 7, StatutAnnonce.Retiree)]
    public async Task UploadSkipsPhotosOutsideTheOwnersEditableListings(
        string user, int bienId, int photoId, StatutAnnonce statut)
    {
        await using var db = await CreateDatabaseAsync(statut);
        using var handler = new CloudinaryHandler();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.cloudinary.com/") };
        var editor = CreateEditor(db, http);

        Assert.IsNull(await editor.UploadDraftPhotoAsync(
            user, bienId, photoId, TestContext.CancellationTokenSource.Token));
        Assert.AreEqual(0, handler.RequestCount);
    }

    public TestContext TestContext { get; set; } = null!;

    private static CloudinaryImageEditor CreateEditor(ApplicationDbContext db, HttpClient http) =>
        new(http, Options.Create(new CloudinaryOptions
        {
            CloudName = "demo", ApiKey = "key", ApiSecret = "secret"
        }), new BienPhotoRepository(db), new PhotoStorage(), new ConfigurationAnnonces());

    private static async Task<ApplicationDbContext> CreateDatabaseAsync(StatutAnnonce statut)
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        db.Biens.Add(new BienEntity
        {
            Id = 12,
            Annonceur = new UtilisateurEntity { IdentityUserId = "proprietaire" },
            StatutPublication = statut,
            Images = [new ImageEntity { Id = 7, Chemin = "/uploads/biens/12/photo.png" }]
        });
        await db.SaveChangesAsync();
        return db;
    }

    private sealed class PhotoStorage : IPhotoStorage
    {
        public Stream OpenRead(string path)
        {
            Assert.AreEqual("/uploads/biens/12/photo.png", path);
            return new MemoryStream([137, 80, 78, 71, 13, 10, 26, 10]);
        }

        public Task<string> SaveAsync(int bienId, ReadOnlyMemory<byte> content, string extension,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task DeleteAsync(string path, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class CloudinaryHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            Assert.AreEqual("Basic a2V5OnNlY3JldA==", request.Headers.Authorization?.ToString());

            switch (request.RequestUri?.AbsolutePath)
            {
                case "/v1_1/demo/image/upload":
                    Assert.AreEqual(HttpMethod.Post, request.Method);
                    var form = (MultipartFormDataContent)request.Content!;
                    var parts = form.ToDictionary(part => part.Headers.ContentDisposition!.Name!);
                    Assert.AreEqual("authenticated", await parts["type"].ReadAsStringAsync(cancellationToken));
                    Assert.AreEqual("image/png", parts["file"].Headers.ContentType?.MediaType);
                    return Json(HttpStatusCode.OK, """{"asset_id":"source-id"}""");
                case "/v2/generate/demo/image_to_image":
                    Assert.AreEqual(HttpMethod.Post, request.Method);
                    using (var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)))
                    {
                        JsonElement body = json.RootElement;
                        Assert.AreEqual("source-id", body.GetProperty("reference_images")[0].GetProperty("asset_id").GetString());
                        Assert.AreEqual("temporary", body.GetProperty("target").GetProperty("target_type").GetString());
                        Assert.IsTrue(body.GetProperty("async").GetBoolean());
                    }
                    return Json(HttpStatusCode.Accepted, """{"data":{"task_id":"a10","status":"pending"}}""");
                case "/v2/generate/demo/tasks/a10":
                    Assert.AreEqual(HttpMethod.Get, request.Method);
                    return Json(HttpStatusCode.OK, """
                        {"data":{"task_id":"a10","status":"completed","result":{"assets":[{
                          "format":"png","storage":{"secure_url":"https://res.cloudinary.com/demo/apercu.png",
                          "expires_at":"2026-12-05T13:00:00Z"}}]}}}
                        """);
                default:
                    throw new InvalidOperationException("Requête inattendue.");
            }
        }

        private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
            new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}
