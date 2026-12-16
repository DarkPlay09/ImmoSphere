using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public sealed class HistoriqueConsultationBienConfiguration
    : IEntityTypeConfiguration<HistoriqueConsultationBienEntity>
{
    public void Configure(
        EntityTypeBuilder<HistoriqueConsultationBienEntity> builder)
    {
        builder.ToTable("historique_consultation_bien");

        builder.HasKey(e => new
        {
            e.UtilisateurId,
            e.BienId
        });

        builder.Property(e => e.UtilisateurId)
            .HasColumnName("id_utilisateur");

        builder.Property(e => e.BienId)
            .HasColumnName("id_bien");

        builder.Property(e => e.ConsulteLeUtc)
            .HasColumnName("consulte_le_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne(e => e.Utilisateur)
            .WithMany(u => u.HistoriqueConsultations)
            .HasForeignKey(e => e.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Bien)
            .WithMany(b => b.HistoriqueConsultations)
            .HasForeignKey(e => e.BienId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new
            {
                e.UtilisateurId,
                e.ConsulteLeUtc,
                e.BienId
            })
            .IsDescending(false, true, false)
            .HasDatabaseName("ix_historique_consultation_recent");
    }
}