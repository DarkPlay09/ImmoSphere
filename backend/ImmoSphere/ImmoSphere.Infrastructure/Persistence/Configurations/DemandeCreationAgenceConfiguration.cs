using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public class DemandeModificationRendezVousConfiguration
    : IEntityTypeConfiguration<DemandeModificationRendezVousEntity>
{
    public void Configure(
        EntityTypeBuilder<DemandeModificationRendezVousEntity> builder)
    {
        builder.ToTable("demande_modification_rendez_vous", table =>
        {
            table.HasCheckConstraint(
                "CK_demande_modification_durees",
                "ancienne_duree_minutes > 0 AND nouvelle_duree_minutes > 0");

            table.HasCheckConstraint(
                "CK_demande_modification_participants",
                "id_initiateur <> id_destinataire");

            table.HasCheckConstraint(
                "CK_demande_modification_creneaux",
                "id_ancienne_disponibilite <> id_nouvelle_disponibilite");

            table.HasCheckConstraint(
                "CK_demande_modification_expiration",
                "expire_le_utc > cree_le_utc");

            table.HasCheckConstraint(
                "CK_demande_modification_statut",
                "statut IN (0, 1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_demande_modification_traitement",
                "(statut = 0 AND traitee_le_utc IS NULL) OR " +
                "(statut <> 0 AND traitee_le_utc IS NOT NULL " +
                "AND traitee_le_utc >= cree_le_utc)");
        });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id_demande_modification")
            .ValueGeneratedOnAdd();

        builder.Property(e => e.RendezVousId)
            .HasColumnName("id_rdv")
            .IsRequired();

        builder.Property(e => e.InitiateurId)
            .HasColumnName("id_initiateur")
            .IsRequired();

        builder.Property(e => e.DestinataireId)
            .HasColumnName("id_destinataire")
            .IsRequired();

        builder.Property(e => e.AncienneDisponibiliteId)
            .HasColumnName("id_ancienne_disponibilite")
            .IsRequired();

        builder.Property(e => e.NouvelleDisponibiliteId)
            .HasColumnName("id_nouvelle_disponibilite")
            .IsRequired();

        builder.Property(e => e.AncienneDateHeureUtc)
            .HasColumnName("ancienne_date_heure_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(e => e.AncienneDureeMinutes)
            .HasColumnName("ancienne_duree_minutes")
            .IsRequired();

        builder.Property(e => e.NouvelleDateHeureUtc)
            .HasColumnName("nouvelle_date_heure_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(e => e.NouvelleDureeMinutes)
            .HasColumnName("nouvelle_duree_minutes")
            .IsRequired();

        builder.Property(e => e.CreeLeUtc)
            .HasColumnName("cree_le_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(e => e.ExpireLeUtc)
            .HasColumnName("expire_le_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(e => e.TraiteeLeUtc)
            .HasColumnName("traitee_le_utc")
            .HasColumnType("timestamp with time zone");

        builder.Property(e => e.Statut)
            .HasColumnName("statut")
            .HasConversion<int>()
            .IsRequired();

        builder.HasOne(e => e.RendezVous)
            .WithMany(e => e.DemandesModification)
            .HasForeignKey(e => e.RendezVousId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Initiateur)
            .WithMany()
            .HasForeignKey(e => e.InitiateurId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Destinataire)
            .WithMany()
            .HasForeignKey(e => e.DestinataireId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.AncienneDisponibilite)
            .WithMany()
            .HasForeignKey(e => e.AncienneDisponibiliteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.NouvelleDisponibilite)
            .WithMany()
            .HasForeignKey(e => e.NouvelleDisponibiliteId)
            .OnDelete(DeleteBehavior.Restrict);

        var statutEnAttente =
            (int)StatutDemandeModificationRendezVous.EnAttente;

        builder.HasIndex(
                e => e.RendezVousId,
                "IX_DemandeModification_RendezVousEnAttente")
            .IsUnique()
            .HasFilter($"statut = {statutEnAttente}")
            .HasDatabaseName("UX_demande_modification_rdv_en_attente");

        builder.HasIndex(
                e => e.NouvelleDisponibiliteId,
                "IX_DemandeModification_CreneauEnAttente")
            .IsUnique()
            .HasFilter($"statut = {statutEnAttente}")
            .HasDatabaseName("UX_demande_modification_creneau_en_attente");

        builder.HasIndex(e => e.ExpireLeUtc)
            .HasFilter($"statut = {statutEnAttente}")
            .HasDatabaseName("IX_demande_modification_expiration");
    }
}