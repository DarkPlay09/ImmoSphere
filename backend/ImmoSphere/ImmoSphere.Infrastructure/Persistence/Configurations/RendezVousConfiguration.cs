using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public class RendezVousConfiguration : IEntityTypeConfiguration<RendezVousEntity>
{
    public void Configure(EntityTypeBuilder<RendezVousEntity> builder)
    {
        builder.ToTable("rendez_vous", table =>
        {
            table.HasCheckConstraint(
                "CK_rendez_vous_duree_positive",
                "duree_minutes > 0");
        });

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_rdv").ValueGeneratedOnAdd();
        builder.Property(e => e.DateHeure).HasColumnName("date_heure").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(e => e.DureeMinutes).HasColumnName("duree_minutes").HasColumnType("integer");

        // Associations et clés étrangères
        builder.Property(e => e.BienId).HasColumnName("id_bien");
        builder.HasOne(e => e.Bien)
            .WithMany(e => e.RendezVous)
            .HasForeignKey(e => e.BienId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.ProposeParId).HasColumnName("id_utilisateur_proposeur");
        builder.HasOne(e => e.ProposePar)
            .WithMany(e => e.RendezVousProposes)
            .HasForeignKey(e => e.ProposeParId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.StatutRendezVousId).HasColumnName("id_statut");
        builder.HasOne(e => e.StatutRendezVous)
            .WithMany(e => e.RendezVous)
            .HasForeignKey(e => e.StatutRendezVousId)
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.Property(e => e.DisponibiliteId).HasColumnName("id_disponibilite");
        builder.HasOne(e => e.Disponibilite)
            .WithMany(e => e.RendezVous)
            .HasForeignKey(e => e.DisponibiliteId)
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.Property(e => e.AnnuleLeUtc)
            .HasColumnName("annule_le_utc")
            .HasColumnType("timestamp with time zone");

        builder.Property(e => e.MotifAnnulation)
            .HasColumnName("motif_annulation")
            .HasMaxLength(500);

        builder.Property(e => e.AnnuleParId)
            .HasColumnName("id_utilisateur_annulation");

        builder.HasOne(e => e.AnnulePar)
            .WithMany()
            .HasForeignKey(e => e.AnnuleParId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
