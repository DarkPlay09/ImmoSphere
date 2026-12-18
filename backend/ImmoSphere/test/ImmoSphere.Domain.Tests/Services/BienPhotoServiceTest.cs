using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class BienPhotoServiceTest
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task AddShouldStoreValidPngAndCreatePhoto(bool estRetoucheeParIa)
    {
        var repository = new StubRepository();
        var storage = new StubStorage();
        var service = CreateService(repository, storage);
        byte[] png = [137, 80, 78, 71, 13, 10, 26, 10, 0];

        ResultatAjoutPhotoBrouillon result = await service.AddAsync(
            "identity-user-42",
            12,
            png,
            "image/png",
            " Façade ",
            CancellationToken.None,
            estRetoucheeParIa);

        Assert.AreEqual(StatutAjoutPhotoBrouillon.Ajoutee, result.Statut);
        Assert.IsNotNull(result.Photo);
        Assert.AreEqual(estRetoucheeParIa, result.Photo.EstRetoucheeParIa);
        Assert.AreEqual(".png", storage.ReceivedExtension);
        Assert.AreEqual("Façade", repository.ReceivedAlternativeText);
        Assert.AreEqual(1, storage.SaveCallCount);
        Assert.AreEqual(1, repository.AddCallCount);
    }

    [TestMethod]
    public async Task AddShouldRejectContentWhoseSignatureDoesNotMatchMimeType()
    {
        var repository = new StubRepository();
        var storage = new StubStorage();
        var service = CreateService(repository, storage);

        ResultatAjoutPhotoBrouillon result = await service.AddAsync(
            "identity-user-42",
            12,
            new byte[] { 1, 2, 3, 4 },
            "image/png",
            "Photo",
            CancellationToken.None);

        Assert.AreEqual(
            StatutAjoutPhotoBrouillon.FichierInvalide,
            result.Statut);
        Assert.AreEqual(0, storage.SaveCallCount);
        Assert.AreEqual(0, repository.AddCallCount);
    }

    [TestMethod]
    [DataRow(false, false, StatutAjoutPhotoBrouillon.LimiteAtteinte)]
    [DataRow(true, false, StatutAjoutPhotoBrouillon.Ajoutee)]
    [DataRow(false, true, StatutAjoutPhotoBrouillon.Ajoutee)]
    public async Task AddShouldOnlyCountRegularPhotosTowardTheLimit(
        bool photoExistanteRetouchee, bool nouvellePhotoRetouchee, StatutAjoutPhotoBrouillon statutAttendu)
    {
        var repository = new StubRepository
        {
            Photos = [new PhotoBrouillon(1, "/photo.jpg", 0, "Photo", photoExistanteRetouchee)]
        };
        var storage = new StubStorage();
        var service = CreateService(repository, storage, maximumPhotos: 1);
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0];

        ResultatAjoutPhotoBrouillon result = await service.AddAsync(
            "identity-user-42",
            12,
            jpeg,
            "image/jpeg",
            "Photo",
            CancellationToken.None,
            estRetoucheeParIa: nouvellePhotoRetouchee);

        Assert.AreEqual(statutAttendu, result.Statut);
        Assert.AreEqual(statutAttendu == StatutAjoutPhotoBrouillon.Ajoutee ? 1 : 0, storage.SaveCallCount);
    }

    [TestMethod]
    public async Task DeleteShouldRemoveStoredFileAfterDatabaseDeletion()
    {
        var repository = new StubRepository { DeletedPath = "/photo.jpg" };
        var storage = new StubStorage();
        var service = CreateService(repository, storage);

        bool result = await service.DeleteAsync(
            "identity-user-42",
            12,
            3,
            CancellationToken.None);

        Assert.IsTrue(result);
        Assert.AreEqual("/photo.jpg", storage.DeletedPath);
    }

    [TestMethod]
    public async Task RenameShouldTrimAndPersistAlternativeText()
    {
        var repository = new StubRepository();
        var service = CreateService(repository, new StubStorage());

        bool result = await service.RenameAsync(
            "identity-user-42",
            12,
            3,
            "  Salon rénové  ",
            CancellationToken.None);

        Assert.IsTrue(result);
        Assert.AreEqual("Salon rénové", repository.RenamedAlternativeText);
    }

    private static BienPhotoService CreateService(
        StubRepository repository,
        StubStorage storage,
        int maximumPhotos = 20) =>
        new(
            repository,
            storage,
            new ConfigurationAnnonces
            {
                NombrePhotosMaximum = maximumPhotos,
                TaillePhotoMaximumOctets = 1024
            });

    private sealed class StubRepository : IBienPhotoRepository
    {
        public Task<string?> GetDraftPhotoPathAsync(
            string identityUserId, int bienId, int photoId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public IReadOnlyList<PhotoBrouillon>? Photos { get; set; } = [];
        public string? DeletedPath { get; set; }
        public int AddCallCount { get; private set; }
        public string? ReceivedAlternativeText { get; private set; }
        public string? RenamedAlternativeText { get; private set; }

        public Task<IReadOnlyList<PhotoBrouillon>?> GetAsync(
            string identityUserId,
            int bienId,
            CancellationToken cancellationToken) => Task.FromResult(Photos);

        public Task<PhotoBrouillon> AddAsync(
            string identityUserId,
            int bienId,
            string path,
            string alternativeText,
            CancellationToken cancellationToken,
            bool estRetoucheeParIa)
        {
            AddCallCount++;
            ReceivedAlternativeText = alternativeText;
            return Task.FromResult(
                new PhotoBrouillon(7, path, Photos?.Count ?? 0, alternativeText, estRetoucheeParIa));
        }

        public Task<string?> DeleteAsync(
            string identityUserId,
            int bienId,
            int photoId,
            CancellationToken cancellationToken) => Task.FromResult(DeletedPath);

        public Task<bool> RenameAsync(
            string identityUserId,
            int bienId,
            int photoId,
            string alternativeText,
            CancellationToken cancellationToken)
        {
            RenamedAlternativeText = alternativeText;
            return Task.FromResult(true);
        }

        public Task<bool> ReorderAsync(
            string identityUserId,
            int bienId,
            IReadOnlyList<int> photoIds,
            CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<bool> SetMainAsync(
            string identityUserId,
            int bienId,
            int photoId,
            CancellationToken cancellationToken) => Task.FromResult(true);
    }

    private sealed class StubStorage : IPhotoStorage
    {
        public Stream OpenRead(string path) => throw new NotSupportedException();

        public int SaveCallCount { get; private set; }
        public string? ReceivedExtension { get; private set; }
        public string? DeletedPath { get; private set; }

        public Task<string> SaveAsync(
            int bienId,
            ReadOnlyMemory<byte> content,
            string extension,
            CancellationToken cancellationToken)
        {
            SaveCallCount++;
            ReceivedExtension = extension;
            return Task.FromResult($"/uploads/{bienId}/photo{extension}");
        }

        public Task DeleteAsync(
            string path,
            CancellationToken cancellationToken)
        {
            DeletedPath = path;
            return Task.CompletedTask;
        }
    }
}
