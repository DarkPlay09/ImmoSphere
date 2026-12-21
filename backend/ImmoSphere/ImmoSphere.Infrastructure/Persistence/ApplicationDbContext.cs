using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence;

// Identity gère les comptes et rôles ; UtilisateurEntity contient le profil métier (relation 1-1).
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<BienEntity> Biens => Set<BienEntity>();
    public DbSet<BienCouvertureInternetEntity> CouverturesInternetBiens => Set<BienCouvertureInternetEntity>();
    public DbSet<TypeBienEntity> TypesBien => Set<TypeBienEntity>();
    public DbSet<TypeTransactionEntity> TypesTransaction => Set<TypeTransactionEntity>();
    public DbSet<PebBienEntity> PebBiens => Set<PebBienEntity>();
    public DbSet<ImageEntity> Images => Set<ImageEntity>();
    public DbSet<RetouchePhotoIaEntity> RetouchesPhotoIa => Set<RetouchePhotoIaEntity>();
    public DbSet<Vue360Entity> Vues360 => Set<Vue360Entity>();
    public DbSet<DocumentAdditionnelBienEntity> DocumentsAdditionnelsBiens => Set<DocumentAdditionnelBienEntity>();
    public DbSet<EtatEntity> Etats => Set<EtatEntity>();
    public DbSet<EtatVenteEntity> EtatsVente => Set<EtatVenteEntity>();
    public DbSet<UtilisateurEntity> Utilisateurs => Set<UtilisateurEntity>();
    public DbSet<AgenceEntity> Agences => Set<AgenceEntity>();
    public DbSet<DemandeCreationAgenceEntity> DemandesCreationAgence => Set<DemandeCreationAgenceEntity>();
    public DbSet<AvisEntity> Avis => Set<AvisEntity>();
    public DbSet<ReponseAvisEntity> ReponsesAvis => Set<ReponseAvisEntity>();
    public DbSet<SignalementAvisEntity> SignalementsAvis => Set<SignalementAvisEntity>();
    public DbSet<VenteEntity> Ventes => Set<VenteEntity>();
    public DbSet<RendezVousEntity> RendezVous => Set<RendezVousEntity>();
    public DbSet<DemandeModificationRendezVousEntity> DemandesModificationRendezVous => Set<DemandeModificationRendezVousEntity>();
    public DbSet<NotificationRendezVousEntity> NotificationsRendezVous => Set<NotificationRendezVousEntity>();
    public DbSet<StatutRendezVousEntity> StatutsRendezVous => Set<StatutRendezVousEntity>();
    public DbSet<DisponibiliteEntity> Disponibilites => Set<DisponibiliteEntity>();
    public DbSet<StatutDisponibiliteEntity> StatutsDisponibilite => Set<StatutDisponibiliteEntity>();
    public DbSet<AbonnementEntity> Abonnements => Set<AbonnementEntity>();
    public DbSet<SouscriptionEntity> Souscriptions => Set<SouscriptionEntity>();
    public DbSet<StatutSouscriptionEntity> StatutsSouscription => Set<StatutSouscriptionEntity>();
    public DbSet<ProvinceEntity> Provinces => Set<ProvinceEntity>();
    public DbSet<NotaryEntity> Notaries => Set<NotaryEntity>();
    public DbSet<NotaryAssociationEntity> NotaryAssociations => Set<NotaryAssociationEntity>();
    public DbSet<NotaryAssociationStatusEntity> NotaryAssociationStatuses => Set<NotaryAssociationStatusEntity>();
    public DbSet<NotaryLanguageEntity> NotaryLanguages => Set<NotaryLanguageEntity>();
    public DbSet<TypeChauffageEntity> TypesChauffage => Set<TypeChauffageEntity>();
    public DbSet<TypeConfigurationEntity> TypesConfiguration => Set<TypeConfigurationEntity>();
    public DbSet<InformationAnnexeEntity> InformationsAnnexes => Set<InformationAnnexeEntity>();
    public DbSet<SpecificationEntity> Specifications => Set<SpecificationEntity>();
    public DbSet<EmoticonEntity> Emoticons => Set<EmoticonEntity>();
    public DbSet<FaqEntity> Faqs => Set<FaqEntity>();
    public DbSet<FaqTraductionEntity> TraductionsFaq => Set<FaqTraductionEntity>();
    public DbSet<CategorieFaqEntity> CategoriesFaq => Set<CategorieFaqEntity>();
    public DbSet<FavoriEntity> Favoris => Set<FavoriEntity>();
    public DbSet<HistoriqueConsultationBienEntity> HistoriquesConsultationsBiens => Set<HistoriqueConsultationBienEntity>();
    public DbSet<AgenceAdministrateurEntity> AgencesAdministrateurs => Set<AgenceAdministrateurEntity>();
    public DbSet<AgenceSpecificationEntity> AgencesSpecifications => Set<AgenceSpecificationEntity>();
    public DbSet<BienInformationAnnexeEntity> BiensInformationsAnnexes => Set<BienInformationAnnexeEntity>();
    public DbSet<EmailConfirmationCodeEntity> EmailConfirmationCodes
        => Set<EmailConfirmationCodeEntity>();
    public DbSet<PasswordResetCodeEntity> PasswordResetCodes
        => Set<PasswordResetCodeEntity>();
    public DbSet<HistoriqueEtatCommercialBienEntity>
        HistoriquesEtatsCommerciauxBiens
        => Set<HistoriqueEtatCommercialBienEntity>();
    public DbSet<SuspensionUtilisateurEntity> SuspensionsUtilisateurs
        => Set<SuspensionUtilisateurEntity>();
    public DbSet<AvertissementUtilisateurEntity> AvertissementsUtilisateurs
        => Set<AvertissementUtilisateurEntity>();
    public DbSet<SignalementUtilisateurEntity> SignalementsUtilisateurs
        => Set<SignalementUtilisateurEntity>();
    public DbSet<SignalementBienEntity> SignalementsBiens
        => Set<SignalementBienEntity>();
    public DbSet<DecisionModerationAvisEntity> DecisionsModerationAvis
        => Set<DecisionModerationAvisEntity>();
    public DbSet<DecisionDemandeProEntity> DecisionsDemandesPro
        => Set<DecisionDemandeProEntity>();
    public DbSet<JustificatifDemandeProEntity> JustificatifsDemandesPro
        => Set<JustificatifDemandeProEntity>();
    public DbSet<VersionConditionsUtilisationEntity> VersionsConditionsUtilisation
        => Set<VersionConditionsUtilisationEntity>();
    public DbSet<TraductionConditionsUtilisationEntity> TraductionsConditionsUtilisation
        => Set<TraductionConditionsUtilisationEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // Conserve les tables ASP.NET Core Identity
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
