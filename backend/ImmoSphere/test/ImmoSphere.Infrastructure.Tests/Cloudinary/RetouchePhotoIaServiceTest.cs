using System.Collections.Concurrent;
using System.Net;
using System.Text;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Cloudinary;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace ImmoSphere.Infrastructure.Tests.Cloudinary;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class RetouchePhotoIaServiceTest
{
    private static readonly byte[] Apercu = [137, 80, 78, 71, 13, 10, 26, 10, 42];

    [TestMethod]
    [DataRow(StatutAnnonce.Brouillon)]
    [DataRow(StatutAnnonce.Publiee)]
    public async Task SeulLeProprietairePeutConsulterEtAccepterUneSeuleVariante(StatutAnnonce statut)
    {
        string? connexion = Environment.GetEnvironmentVariable("IMMOSPHERE_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(connexion))
        {
            Assert.Inconclusive("PostgreSQL de test non configuré.");
            return;
        }

        var database = new NpgsqlConnectionStringBuilder(connexion)
        {
            Database = $"immosphere_test_{Guid.NewGuid():N}",
            Pooling = false
        };
        var dbOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(database.ConnectionString).Options;
        await using var db = new ApplicationDbContext(dbOptions);
        var storage = new PhotoStorage();
        using var http = new HttpClient(new CloudinaryHandler())
        {
            BaseAddress = new Uri("https://api.cloudinary.com/")
        };

        RetouchePhotoIaService CreateService(ApplicationDbContext context)
        {
            var configuration = new ConfigurationAnnonces { NombrePhotosMaximum = 1 };
            var repository = new BienPhotoRepository(context);
            var editor = new CloudinaryImageEditor(http, Options.Create(new CloudinaryOptions
            {
                CloudName = "demo", ApiKey = "key", ApiSecret = "secret"
            }), repository, storage, configuration);
            return new RetouchePhotoIaService(context, editor, new BienPhotoService(repository, storage, configuration),
                storage, TimeProvider.System, NullLogger<RetouchePhotoIaService>.Instance);
        }

        try
        {
            await db.Database.MigrateAsync();
            var avant = new ImageEntity
            {
                Chemin = "/uploads/avant.png", TexteAlternatif = "Façade", Ordre = 0
            };
            var source = new ImageEntity
            {
                Chemin = "/uploads/source.png", TexteAlternatif = "Séjour", Ordre = 1
            };
            var apres = new ImageEntity
            {
                Chemin = "/uploads/apres.png", TexteAlternatif = "Cuisine", Ordre = 2
            };
            var bien = new BienEntity
            {
                StatutPublication = statut,
                DatePublication = statut == StatutAnnonce.Publiee ? DateTime.UtcNow : null,
                TypeBien = new TypeBienEntity { Libelle = "Maison" },
                TypeTransaction = new TypeTransactionEntity { Libelle = "Vente" },
                Annonceur = new UtilisateurEntity
                {
                    IdentityUserId = "owner",
                    IdentityUser = new ApplicationUser { Id = "owner" }
                },
                Images = [avant, source, apres]
            };
            db.Biens.Add(bien);
            await db.SaveChangesAsync();

            var service = CreateService(db);
            SuiviRetouchePhotoIa retouche = await service.StartAsync(
                "owner", bien.Id, source.Id, "Ajoute un canapé", CancellationToken.None);
            var refus = await Assert.ThrowsExactlyAsync<RetouchePhotoIaException>(() =>
                service.GetAsync("autre", bien.Id, source.Id, retouche.Id, CancellationToken.None));
            Assert.AreEqual(HttpStatusCode.NotFound, refus.Status);

            var suivi = await service.GetAsync("owner", bien.Id, source.Id, retouche.Id, CancellationToken.None);
            Assert.AreEqual(StatutRetouchePhotoIa.Terminee, suivi.Statut);
            var preview = await service.GetPreviewAsync("owner", bien.Id, source.Id, retouche.Id, CancellationToken.None);
            CollectionAssert.AreEqual(Apercu, preview.Content);

            async Task<PhotoBrouillon> AcceptInNewScopeAsync()
            {
                await using var context = new ApplicationDbContext(dbOptions);
                return await CreateService(context).AcceptAsync(
                    "owner", bien.Id, source.Id, retouche.Id, CancellationToken.None);
            }

            PhotoBrouillon[] resultats = await Task.WhenAll(AcceptInNewScopeAsync(), AcceptInNewScopeAsync());
            Assert.AreEqual(resultats[0].Id, resultats[1].Id);
            Assert.IsTrue(resultats[0].EstRetoucheeParIa);
            Assert.AreEqual(2, resultats[0].Ordre);
            Assert.AreEqual(4, await db.Images.CountAsync(i => i.BienId == bien.Id));
            Assert.IsTrue(await db.Images.AnyAsync(i => i.Id == source.Id && !i.EstRetoucheeParIa));
            int[] photosOrdonnees = await db.Images.AsNoTracking()
                .Where(i => i.BienId == bien.Id)
                .OrderBy(i => i.Ordre)
                .Select(i => i.Id)
                .ToArrayAsync();
            CollectionAssert.AreEqual(
                new[] { avant.Id, source.Id, resultats[0].Id, apres.Id },
                photosOrdonnees);
            Assert.AreEqual(1, storage.Variantes.Count);
            CollectionAssert.AreEqual(preview.Content, storage.Variantes[resultats[0].Chemin]);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class PhotoStorage : IPhotoStorage
    {
        public ConcurrentDictionary<string, byte[]> Variantes { get; } = new();

        public Stream OpenRead(string path) => new MemoryStream([137, 80, 78, 71, 13, 10, 26, 10, 12]);

        public Task<string> SaveAsync(int bienId, ReadOnlyMemory<byte> content, string extension, CancellationToken token)
        {
            string path = $"/uploads/{bienId}/{Guid.NewGuid()}{extension}";
            Variantes[path] = content.ToArray();
            return Task.FromResult(path);
        }

        public Task DeleteAsync(string path, CancellationToken token)
        {
            Variantes.TryRemove(path, out _);
            return Task.CompletedTask;
        }
    }

    private sealed class CloudinaryHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var response = request.RequestUri?.AbsolutePath switch
            {
                "/v1_1/demo/image/upload" => Json(HttpStatusCode.OK, """{"asset_id":"source-id"}"""),
                "/v2/generate/demo/image_to_image" => Json(HttpStatusCode.Accepted, """{"data":{"task_id":"a10"}}"""),
                "/v2/generate/demo/tasks/a10" => Json(HttpStatusCode.OK, $$"""
                    {"data":{"task_id":"a10","status":"completed","result":{"assets":[
                    {"format":"png","storage":{"secure_url":"https://upload-global.cloudinary.com/preview",
                    "expires_at":"{{DateTimeOffset.UtcNow.AddMinutes(10):O}}" } } ] } } }
                    """),
                "/v1_1/demo/destroy" => Json(HttpStatusCode.OK, """{"result":"ok"}"""),
                "/preview" => Preview(request),
                _ => throw new InvalidOperationException("Requête inattendue.")
            };
            return Task.FromResult(response);
        }

        private static HttpResponseMessage Preview(HttpRequestMessage request)
        {
            Assert.IsNull(request.Headers.Authorization);
            return new(HttpStatusCode.OK) { Content = new ByteArrayContent(Apercu) };
        }

        private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
            new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}
