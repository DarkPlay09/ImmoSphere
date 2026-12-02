using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class RendezVousRepositoryTest
{
    private DbContextOptions<ApplicationDbContext>? _options;

    private int _bienId;
    private int _creneauId;
    private int _creneauChevaucheId;
    private int _creneauSuivantId;

    private static readonly DateTimeOffset Maintenant =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly TimeProvider _timeProvider =
        new FixedTimeProvider();

    [TestInitialize]
    public async Task Initialize()
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "IMMOSPHERE_TEST_POSTGRES");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Assert.Inconclusive(
                "La connexion PostgreSQL de test n'est pas configurée.");

            return;
        }

        var builder = new NpgsqlConnectionStringBuilder(
            connectionString)
        {
            Database = $"immosphere_test_{Guid.NewGuid():N}",
            Pooling = false,
            CommandTimeout = 30
        };

        _options =
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(builder.ConnectionString)
                .Options;

        await using var context = CreateContext();

        await context.Database.MigrateAsync();

        await SeedAsync(context);
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        if (_options is null)
        {
            return;
        }

        await using var context = CreateContext();

        await context.Database.EnsureDeletedAsync();
    }

    // ==========================================
    // CRÉATION ET PERSISTANCE
    // ==========================================

    [TestMethod]
    public async Task ShouldCreateAppointmentAndReserveSlot()
    {
        var result = await ReserveAsync(
            "client-1",
            _creneauId);

        Assert.AreEqual(
            StatutCreationRendezVous.Cree,
            result.Statut);

        Assert.IsNotNull(result.RendezVousId);

        await using var context = CreateContext();

        var appointment = await context.RendezVous
            .Include(r => r.StatutRendezVous)
            .SingleAsync(r => r.Id == result.RendezVousId);

        var slot = await context.Disponibilites
            .Include(d => d.StatutDisponibilite)
            .SingleAsync(d => d.Id == _creneauId);

        Assert.AreEqual(
            StatutsRendezVous.Propose,
            appointment.StatutRendezVous!.Libelle);

        Assert.AreEqual(
            StatutsDisponibilite.Reserve,
            slot.StatutDisponibilite!.Libelle);

        Assert.AreEqual<int?>(
            _creneauId,
            appointment.DisponibiliteId);

        Assert.AreEqual<int?>(60, appointment.DureeMinutes);

        Assert.AreEqual(
            new DateTime(
                2026, 12, 4, 13, 0, 0, DateTimeKind.Utc),
            appointment.DateHeure);
    }

    // ==========================================
    // RÉSERVATIONS CONCURRENTES
    // ==========================================

    [TestMethod]
    public async Task SameSlotShouldNotBeReservedTwice()
    {
        var results = await Task.WhenAll(
            ReserveAsync("client-1", _creneauId),
            ReserveAsync("client-2", _creneauId));

        CollectionAssert.AreEquivalent(
            new[]
            {
                StatutCreationRendezVous.Cree,
                StatutCreationRendezVous.CreneauIndisponible
            },
            results.Select(r => r.Statut).ToArray());

        await using var context = CreateContext();

        Assert.AreEqual(
            1,
            await context.RendezVous.CountAsync());
    }

    [TestMethod]
    public async Task OverlappingSlotsShouldNotBeReservedTogether()
    {
        var results = await Task.WhenAll(
            ReserveAsync("client-1", _creneauId),
            ReserveAsync("client-2", _creneauChevaucheId));

        CollectionAssert.AreEquivalent(
            new[]
            {
                StatutCreationRendezVous.Cree,
                StatutCreationRendezVous.CreneauIndisponible
            },
            results.Select(r => r.Statut).ToArray());

        await using var context = CreateContext();

        Assert.AreEqual(
            1,
            await context.RendezVous.CountAsync());
    }

    [TestMethod]
    public async Task AdjacentSlotsShouldBeAccepted()
    {
        var first = await ReserveAsync(
            "client-1",
            _creneauId);

        var second = await ReserveAsync(
            "client-2",
            _creneauSuivantId);

        Assert.AreEqual(
            StatutCreationRendezVous.Cree,
            first.Statut);

        Assert.AreEqual(
            StatutCreationRendezVous.Cree,
            second.Statut);
    }

    // ==========================================
    // CONSULTATION DES DISPONIBILITÉS
    // ==========================================

    [TestMethod]
    public async Task ReservedAndOverlappingSlotsShouldBeHidden()
    {
        await ReserveAsync("client-1", _creneauId);

        await using var context = CreateContext();

        var repository =
            new DisponibiliteRepository(context);

        var slots =
            await repository.GetDisponibilitesLibresAsync(
                _bienId,
                Maintenant);

        CollectionAssert.AreEqual(
            new[] { _creneauSuivantId },
            slots.Select(s => s.Id).ToArray());
    }

    // ==========================================
    // AUTORISATIONS
    // ==========================================

    [TestMethod]
    public async Task OwnerShouldNotReserveOwnProperty()
    {
        var result = await ReserveAsync(
            "owner",
            _creneauId);

        Assert.AreEqual(
            StatutCreationRendezVous.PropreBien,
            result.Statut);

        await using var context = CreateContext();

        Assert.AreEqual(
            0,
            await context.RendezVous.CountAsync());
    }

    [TestMethod]
    public async Task UnknownUserShouldNotReserveSlot()
    {
        var result = await ReserveAsync(
            "unknown-user",
            _creneauId);

        Assert.AreEqual(
            StatutCreationRendezVous.DemandeurIntrouvable,
            result.Statut);
    }

    [TestMethod]
    public async Task OtherUserShouldNotAcceptAppointment()
    {
        var reservation = await ReserveAsync(
            "client-1",
            _creneauId);

        var result = await TraiterAsync(
            "client-2",
            reservation.RendezVousId!.Value,
            true);

        Assert.AreEqual(
            StatutTraitementRendezVous.Interdit,
            result);

        await using var context = CreateContext();

        var appointment = await context.RendezVous
            .Include(r => r.StatutRendezVous)
            .SingleAsync();

        Assert.AreEqual(
            StatutsRendezVous.Propose,
            appointment.StatutRendezVous!.Libelle);
    }

    // ==========================================
    // ACCEPTATION ET REFUS
    // ==========================================

    [TestMethod]
    public async Task AcceptanceShouldKeepSlotReserved()
    {
        var reservation = await ReserveAsync(
            "client-1",
            _creneauId);

        var result = await TraiterAsync(
            "owner",
            reservation.RendezVousId!.Value,
            true);

        Assert.AreEqual(
            StatutTraitementRendezVous.Traite,
            result);

        await using var context = CreateContext();

        var appointment = await context.RendezVous
            .Include(r => r.StatutRendezVous)
            .SingleAsync();

        var slot = await context.Disponibilites
            .Include(d => d.StatutDisponibilite)
            .SingleAsync(d => d.Id == _creneauId);

        Assert.AreEqual(
            StatutsRendezVous.Accepte,
            appointment.StatutRendezVous!.Libelle);

        Assert.AreEqual(
            StatutsDisponibilite.Reserve,
            slot.StatutDisponibilite!.Libelle);
    }

    [TestMethod]
    public async Task RefusalShouldReleaseSlot()
    {
        var reservation = await ReserveAsync(
            "client-1",
            _creneauId);

        var result = await TraiterAsync(
            "owner",
            reservation.RendezVousId!.Value,
            false);

        Assert.AreEqual(
            StatutTraitementRendezVous.Traite,
            result);

        await using var context = CreateContext();

        var appointment = await context.RendezVous
            .Include(r => r.StatutRendezVous)
            .SingleAsync();

        var slot = await context.Disponibilites
            .Include(d => d.StatutDisponibilite)
            .SingleAsync(d => d.Id == _creneauId);

        Assert.AreEqual(
            StatutsRendezVous.Refuse,
            appointment.StatutRendezVous!.Libelle);

        Assert.AreEqual(
            StatutsDisponibilite.Libre,
            slot.StatutDisponibilite!.Libelle);
    }

    [TestMethod]
    public async Task RefusedSlotShouldBeReservableAgain()
    {
        var first = await ReserveAsync(
            "client-1",
            _creneauId);

        await TraiterAsync(
            "owner",
            first.RendezVousId!.Value,
            false);

        var second = await ReserveAsync(
            "client-2",
            _creneauId);

        Assert.AreEqual(
            StatutCreationRendezVous.Cree,
            second.Statut);

        Assert.AreNotEqual(
            first.RendezVousId,
            second.RendezVousId);

        await using var context = CreateContext();

        Assert.AreEqual(
            2,
            await context.RendezVous.CountAsync());
    }

    [TestMethod]
    public async Task RepeatedRefusalShouldNotReleaseNewReservation()
    {
        var first = await ReserveAsync(
            "client-1",
            _creneauId);

        await TraiterAsync(
            "owner",
            first.RendezVousId!.Value,
            false);

        var second = await ReserveAsync(
            "client-2",
            _creneauId);

        Assert.AreEqual(
            StatutCreationRendezVous.Cree,
            second.Statut);

        var repeated = await TraiterAsync(
            "owner",
            first.RendezVousId.Value,
            false);

        Assert.AreEqual(
            StatutTraitementRendezVous.Traite,
            repeated);

        await using var context = CreateContext();

        var slot = await context.Disponibilites
            .Include(d => d.StatutDisponibilite)
            .SingleAsync(d => d.Id == _creneauId);

        Assert.AreEqual(
            StatutsDisponibilite.Reserve,
            slot.StatutDisponibilite!.Libelle);
    }

    [TestMethod]
    public async Task AcceptedAppointmentShouldNotBeRefused()
    {
        var reservation = await ReserveAsync(
            "client-1",
            _creneauId);

        await TraiterAsync(
            "owner",
            reservation.RendezVousId!.Value,
            true);

        var result = await TraiterAsync(
            "owner",
            reservation.RendezVousId.Value,
            false);

        Assert.AreEqual(
            StatutTraitementRendezVous.EtatInvalide,
            result);
    }

    // ==========================================
    // ISOLATION DES DONNÉES
    // ==========================================

    [TestMethod]
    public async Task UsersShouldOnlySeeTheirOwnAppointments()
    {
        await ReserveAsync("client-1", _creneauId);

        await ReserveAsync("client-2", _creneauSuivantId);

        await using var context = CreateContext();

        var repository = new RendezVousRepository(
            context,
            _timeProvider);

        var clientId = await repository
            .FindUtilisateurIdAsync("client-1");

        var ownerId = await repository
            .FindUtilisateurIdAsync("owner");

        var mine = await repository.GetMesDemandesAsync(
            clientId!.Value);

        var received = await repository.GetDemandesRecuesAsync(
            ownerId!.Value);

        var clientReceived = await repository
            .GetDemandesRecuesAsync(clientId.Value);

        Assert.AreEqual(1, mine.Count);
        Assert.AreEqual(2, received.Count);
        Assert.AreEqual(0, clientReceived.Count);
    }

    // ==========================================
    // MÉTHODES UTILITAIRES
    // ==========================================

    private ApplicationDbContext CreateContext()
    {
        return new ApplicationDbContext(_options!);
    }

    private async Task<ResultatCreationRendezVous> ReserveAsync(
        string identityUserId,
        int disponibiliteId)
    {
        await using var context = CreateContext();

        var repository = new RendezVousRepository(
            context,
            _timeProvider);

        return await repository.CreateAsync(
            identityUserId,
            _bienId,
            disponibiliteId);
    }

    private async Task<StatutTraitementRendezVous> TraiterAsync(
        string identityUserId,
        int rendezVousId,
        bool accepter)
    {
        await using var context = CreateContext();

        var repository = new RendezVousRepository(
            context,
            _timeProvider);

        return await repository.TraiterAsync(
            identityUserId,
            rendezVousId,
            accepter);
    }

    private async Task SeedAsync(
        ApplicationDbContext context)
    {
        var owner = CreateUtilisateur("owner");
        var client1 = CreateUtilisateur("client-1");
        var client2 = CreateUtilisateur("client-2");

        context.Utilisateurs.AddRange(
            owner,
            client1,
            client2);

        var libre = new StatutDisponibiliteEntity
        {
            Libelle = StatutsDisponibilite.Libre
        };

        context.StatutsDisponibilite.AddRange(
            libre,
            new StatutDisponibiliteEntity
            {
                Libelle = StatutsDisponibilite.Reserve
            });

        context.StatutsRendezVous.AddRange(
            new StatutRendezVousEntity
            {
                Libelle = StatutsRendezVous.Propose
            },
            new StatutRendezVousEntity
            {
                Libelle = StatutsRendezVous.Accepte
            },
            new StatutRendezVousEntity
            {
                Libelle = StatutsRendezVous.Refuse
            },
            new StatutRendezVousEntity
            {
                Libelle = StatutsRendezVous.Annule
            });

        var bien = new BienEntity
        {
            Titre = "Maison de test",
            TypeBien = new TypeBienEntity { Libelle = "Maison" },
            TypeTransaction = new TypeTransactionEntity { Libelle = "Vente" },
            StatutPublication = StatutAnnonce.Publiee,
            DatePublication =
                new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc),
            Annonceur = owner
        };

        context.Biens.Add(bien);

        var date = new DateOnly(2026, 12, 4);

        var premier = new DisponibiliteEntity
        {
            Bien = bien,
            StatutDisponibilite = libre,
            Date = date,
            Heure = new TimeOnly(14, 0),
            DureeMinutes = 60
        };

        var chevauchement = new DisponibiliteEntity
        {
            Bien = bien,
            StatutDisponibilite = libre,
            Date = date,
            Heure = new TimeOnly(14, 30),
            DureeMinutes = 30
        };

        var suivant = new DisponibiliteEntity
        {
            Bien = bien,
            StatutDisponibilite = libre,
            Date = date,
            Heure = new TimeOnly(15, 0),
            DureeMinutes = 45
        };

        context.Disponibilites.AddRange(
            premier,
            chevauchement,
            suivant);

        await context.SaveChangesAsync();

        _bienId = bien.Id;
        _creneauId = premier.Id;
        _creneauChevaucheId = chevauchement.Id;
        _creneauSuivantId = suivant.Id;
    }

    private static UtilisateurEntity CreateUtilisateur(
        string identityId)
    {
        return new UtilisateurEntity
        {
            Nom = "Test",
            Prenom = identityId,
            IdentityUserId = identityId,

            IdentityUser = new ApplicationUser
            {
                Id = identityId,
                UserName = identityId,
                NormalizedUserName =
                    identityId.ToUpperInvariant()
            }
        };
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return Maintenant;
        }
    }
}
