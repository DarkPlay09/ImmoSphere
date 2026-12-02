using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public sealed class NotificationRendezVousConfiguration
    : IEntityTypeConfiguration<NotificationRendezVousEntity>
{
    public void Configure(
        EntityTypeBuilder<NotificationRendezVousEntity> builder)
    {
        builder.ToTable("notification_rendez_vous");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id_notification")
            .ValueGeneratedOnAdd();

        builder.Property(e => e.RendezVousId)
            .HasColumnName("id_rdv")
            .IsRequired();

        builder.Property(e => e.DestinataireId)
            .HasColumnName("id_destinataire");

        builder.Property(e => e.Sujet)
            .HasColumnName("sujet")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.Contenu)
            .HasColumnName("contenu")
            .IsRequired();

        builder.Property(e => e.CreeLeUtc)
            .HasColumnName("cree_le_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(e => e.ProchaineTentativeUtc)
            .HasColumnName("prochaine_tentative_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(e => e.EnvoyeLeUtc)
            .HasColumnName("envoye_le_utc")
            .HasColumnType("timestamp with time zone");

        builder.Property(e => e.Tentatives)
            .HasColumnName("tentatives")
            .HasDefaultValue(0);

        builder.Property(e => e.DerniereErreur)
            .HasColumnName("derniere_erreur")
            .HasMaxLength(200);

        builder.HasIndex(e => new
            {
                e.ProchaineTentativeUtc,
                e.Id
            })
            .HasFilter("envoye_le_utc IS NULL");

        builder.HasIndex(e => e.RendezVousId);
    }
}