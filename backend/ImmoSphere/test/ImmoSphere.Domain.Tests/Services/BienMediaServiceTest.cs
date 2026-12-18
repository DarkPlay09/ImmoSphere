using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class BienMediaServiceTest
{
    [TestMethod]
    public async Task AddVue360ShouldStoreValidWebpAndCreateView()
    {
        var repository = new StubRepository();
        var storage = new StubStorage();
        var service = CreateService(repository, storage);
        byte[] webp = [82, 73, 70, 70, 0, 0, 0, 0, 87, 69, 66, 80];

        ResultatAjoutVue360 result = await service.AddVue360Async(
            "identity-user-42",
            12,
            webp,
            "image/webp",
            " Salon ",
            " Vue panoramique ",
            CancellationToken.None);

        Assert.AreEqual(StatutDepotMediaBrouillon.Ajoute, result.Statut);
        Assert.AreEqual(".webp", storage.ReceivedExtension);
        Assert.AreEqual("uploads/biens-360", storage.ReceivedRoot);
        Assert.AreEqual("Salon", repository.ReceivedLabel);
        Assert.AreEqual("Vue panoramique", repository.ReceivedAlternativeText);
        Assert.AreEqual(1, storage.SaveCallCount);
        Assert.AreEqual(1, repository.AddVueCallCount);
    }

    [TestMethod]
    public async Task AddVue360ShouldRejectContentWhoseSignatureDoesNotMatchMimeType()
    {
        var repository = new StubRepository();
        var storage = new StubStorage();
        var service = CreateService(repository, storage);

        ResultatAjoutVue360 result = await service.AddVue360Async(
            "identity-user-42",
            12,
            new byte[] { 1, 2, 3, 4 },
            "image/png",
            "Salon",
            "Vue panoramique",
            CancellationToken.None);

        Assert.AreEqual(StatutDepotMediaBrouillon.FichierInvalide, result.Statut);
        Assert.AreEqual(0, storage.SaveCallCount);
        Assert.AreEqual(0, repository.AddVueCallCount);
    }

    [TestMethod]
    public async Task RenameVue360ShouldTrimAndPersistRoomLabel()
    {
        var repository = new StubRepository();
        var service = CreateService(repository, new StubStorage());

        bool result = await service.RenameVue360Async(
            "identity-user-42", 12, 7, "  Salon principal  ", CancellationToken.None);

        Assert.IsTrue(result);
        Assert.AreEqual("Salon principal", repository.RenamedViewLabel);
    }

    [TestMethod]
    public async Task ReplacePebShouldStorePdfAndDeletePreviousFile()
    {
        var repository = new StubRepository { PreviousPebPath = "/uploads/peb/ancien.pdf" };
        var storage = new StubStorage();
        var service = CreateService(repository, storage);
        byte[] pdf = "%PDF-1.7"u8.ToArray();

        ResultatDepotPeb result = await service.ReplacePebAsync(
            "identity-user-42",
            12,
            pdf,
            "application/pdf",
            CancellationToken.None);

        Assert.AreEqual(StatutDepotMediaBrouillon.Ajoute, result.Statut);
        Assert.AreEqual(".pdf", storage.ReceivedExtension);
        Assert.AreEqual("uploads/peb", storage.ReceivedRoot);
        CollectionAssert.Contains(storage.DeletedPaths, "/uploads/peb/ancien.pdf");
    }

    [TestMethod]
    public async Task ReplacePebShouldRejectFileWithoutPdfSignature()
    {
        var repository = new StubRepository();
        var storage = new StubStorage();
        var service = CreateService(repository, storage);

        ResultatDepotPeb result = await service.ReplacePebAsync(
            "identity-user-42",
            12,
            "not-a-pdf"u8.ToArray(),
            "application/pdf",
            CancellationToken.None);

        Assert.AreEqual(StatutDepotMediaBrouillon.FichierInvalide, result.Statut);
        Assert.AreEqual(0, storage.SaveCallCount);
        Assert.AreEqual(0, repository.ReplacePebCallCount);
    }

    [TestMethod]
    public async Task AddAdditionalDocumentShouldStoreValidPdfWithOriginalName()
    {
        var repository = new StubRepository();
        var storage = new StubStorage();
        var service = CreateService(repository, storage);

        ResultatAjoutDocumentAdditionnel result = await service.AddDocumentAdditionnelAsync(
            "identity-user-42",
            12,
            "%PDF-1.7 plan"u8.ToArray(),
            "application/pdf",
            "plan-rez-de-chaussee.pdf",
            CancellationToken.None);

        Assert.AreEqual(StatutDepotMediaBrouillon.Ajoute, result.Statut);
        Assert.AreEqual("plan-rez-de-chaussee.pdf", result.Document?.Nom);
        Assert.AreEqual("uploads/documents-biens", storage.ReceivedRoot);
        Assert.AreEqual(".pdf", storage.ReceivedExtension);
    }

    [TestMethod]
    public async Task AddAdditionalDocumentShouldRejectTheTwentyFirstDocument()
    {
        var repository = new StubRepository
        {
            Documents = Enumerable.Range(1, 20)
                .Select(index => new DocumentAdditionnelBrouillon(index, $"{index}.pdf", $"/{index}.pdf", "application/pdf", 8, index - 1))
                .ToArray()
        };
        var storage = new StubStorage();
        var service = CreateService(repository, storage);

        ResultatAjoutDocumentAdditionnel result = await service.AddDocumentAdditionnelAsync(
            "identity-user-42", 12, "%PDF-1.7"u8.ToArray(), "application/pdf", "extra.pdf", CancellationToken.None);

        Assert.AreEqual(StatutDepotMediaBrouillon.LimiteAtteinte, result.Statut);
        Assert.AreEqual(0, storage.SaveCallCount);
    }

    private static BienMediaService CreateService(StubRepository repository, StubStorage storage) =>
        new(
            repository,
            storage,
            new ConfigurationAnnonces
            {
                NombreVues360Maximum = 20,
                TailleVue360MaximumOctets = 1024,
                TaillePebMaximumOctets = 1024,
                RepertoireVues360 = "uploads/biens-360",
                RepertoirePeb = "uploads/peb",
                NombreDocumentsAdditionnelsMaximum = 20,
                TailleDocumentAdditionnelMaximumOctets = 1024,
                RepertoireDocumentsAdditionnels = "uploads/documents-biens"
            });

    private sealed class StubRepository : IBienMediaRepository
    {
        public IReadOnlyList<Vue360Brouillon>? Views { get; set; } = [];
        public string? PreviousPebPath { get; set; }
        public IReadOnlyList<DocumentAdditionnelBrouillon>? Documents { get; set; } = [];
        public int AddVueCallCount { get; private set; }
        public int ReplacePebCallCount { get; private set; }
        public string? ReceivedLabel { get; private set; }
        public string? ReceivedAlternativeText { get; private set; }
        public string? RenamedViewLabel { get; private set; }

        public Task<IReadOnlyList<Vue360Brouillon>?> GetVues360Async(string identityUserId, int bienId, CancellationToken cancellationToken) =>
            Task.FromResult(Views);

        public Task<Vue360Brouillon> AddVue360Async(string identityUserId, int bienId, string path, string label, string alternativeText, CancellationToken cancellationToken)
        {
            AddVueCallCount++;
            ReceivedLabel = label;
            ReceivedAlternativeText = alternativeText;
            return Task.FromResult(new Vue360Brouillon(7, label, path, Views?.Count ?? 0, alternativeText));
        }

        public Task<string?> DeleteVue360Async(string identityUserId, int bienId, int vueId, CancellationToken cancellationToken) =>
            Task.FromResult<string?>(null);

        public Task<bool> RenameVue360Async(string identityUserId, int bienId, int vueId, string label, CancellationToken cancellationToken)
        {
            RenamedViewLabel = label;
            return Task.FromResult(true);
        }

        public Task<bool> ReorderVues360Async(string identityUserId, int bienId, IReadOnlyList<int> vueIds, CancellationToken cancellationToken) =>
            Task.FromResult(true);

        public Task<FichierPebBrouillon?> GetPebAsync(string identityUserId, int bienId, CancellationToken cancellationToken) =>
            Task.FromResult<FichierPebBrouillon?>(new(PreviousPebPath));

        public Task<(bool Found, string? PreviousPath)> ReplacePebAsync(string identityUserId, int bienId, string path, CancellationToken cancellationToken)
        {
            ReplacePebCallCount++;
            return Task.FromResult((true, PreviousPebPath));
        }

        public Task<(bool Found, string? PreviousPath)> DeletePebAsync(string identityUserId, int bienId, CancellationToken cancellationToken) =>
            Task.FromResult((true, PreviousPebPath));

        public Task<IReadOnlyList<DocumentAdditionnelBrouillon>?> GetDocumentsAdditionnelsAsync(string identityUserId, int bienId, CancellationToken cancellationToken) =>
            Task.FromResult(Documents);

        public Task<DocumentAdditionnelBrouillon> AddDocumentAdditionnelAsync(string identityUserId, int bienId, string path, string name, string contentType, long size, CancellationToken cancellationToken) =>
            Task.FromResult(new DocumentAdditionnelBrouillon(1, name, path, contentType, size, Documents?.Count ?? 0));

        public Task<string?> DeleteDocumentAdditionnelAsync(string identityUserId, int bienId, int documentId, CancellationToken cancellationToken) =>
            Task.FromResult<string?>(null);
    }

    private sealed class StubStorage : IBienAssetStorage
    {
        public int SaveCallCount { get; private set; }
        public string? ReceivedRoot { get; private set; }
        public string? ReceivedExtension { get; private set; }
        public List<string> DeletedPaths { get; } = [];

        public Task<string> SaveAsync(int bienId, string relativeRoot, ReadOnlyMemory<byte> content, string extension, CancellationToken cancellationToken)
        {
            SaveCallCount++;
            ReceivedRoot = relativeRoot;
            ReceivedExtension = extension;
            return Task.FromResult($"/{relativeRoot}/{bienId}/fichier{extension}");
        }

        public Task DeleteAsync(string path, CancellationToken cancellationToken)
        {
            DeletedPaths.Add(path);
            return Task.CompletedTask;
        }
    }
}
