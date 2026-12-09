using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public class NotaryAssociationConfiguration : IEntityTypeConfiguration<NotaryAssociationEntity>
{
    public const string ActiveIndex = "UX_association_notaire_active";

    public void Configure(EntityTypeBuilder<NotaryAssociationEntity> builder)
    {
        builder.ToTable("association_notaire");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_association").ValueGeneratedNever();
        builder.Property(e => e.UtilisateurId).HasColumnName("id_utilisateur");
        builder.Property(e => e.NotaryId).HasColumnName("id_notaire");
        builder.Property(e => e.BienId).HasColumnName("id_bien");
        builder.Property(e => e.Message).HasColumnName("message").HasMaxLength(1000);
        builder.Property(e => e.StatusId).HasColumnName("id_statut").IsConcurrencyToken();
        builder.Property(e => e.SubmittedAtUtc).HasColumnName("date_envoi_utc");

        builder.HasOne(e => e.Utilisateur).WithMany().HasForeignKey(e => e.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Notary).WithMany().HasForeignKey(e => e.NotaryId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Bien).WithMany().HasForeignKey(e => e.BienId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Status).WithMany().HasForeignKey(e => e.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        // Un utilisateur ne peut avoir qu'une association en attente ou acceptée pour un même bien.
        builder.HasIndex(e => new { e.UtilisateurId, e.BienId }).IsUnique()
            .HasDatabaseName(ActiveIndex).HasFilter($"id_statut IN ({NotaryAssociationStatuses.Pending}, {NotaryAssociationStatuses.Accepted})");
    }
}
