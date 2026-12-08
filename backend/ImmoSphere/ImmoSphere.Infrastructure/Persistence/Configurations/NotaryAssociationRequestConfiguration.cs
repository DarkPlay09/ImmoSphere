using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public class NotaryAssociationRequestConfiguration : IEntityTypeConfiguration<NotaryAssociationRequestEntity>
{
    public const string PendingIndex = "UX_demande_association_notaire_pending";

    public void Configure(EntityTypeBuilder<NotaryAssociationRequestEntity> builder)
    {
        builder.ToTable("demande_association_notaire");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_demande").ValueGeneratedNever();
        builder.Property(e => e.UtilisateurId).HasColumnName("id_utilisateur");
        builder.Property(e => e.NotaryId).HasColumnName("id_notaire");
        builder.Property(e => e.BienId).HasColumnName("id_bien");
        builder.Property(e => e.Message).HasColumnName("message").HasMaxLength(1000);
        builder.Property(e => e.Status).HasColumnName("statut").HasMaxLength(20).IsRequired();
        builder.Property(e => e.SubmittedAtUtc).HasColumnName("date_envoi_utc");

        builder.HasOne(e => e.Utilisateur).WithMany().HasForeignKey(e => e.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Notary).WithMany().HasForeignKey(e => e.NotaryId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Bien).WithMany().HasForeignKey(e => e.BienId)
            .OnDelete(DeleteBehavior.Cascade);

        // Un utilisateur ne peut avoir qu'une demande en attente pour un même bien.
        builder.HasIndex(e => new { e.UtilisateurId, e.BienId }).IsUnique()
            .HasDatabaseName(PendingIndex).HasFilter("statut = 'pending'");
    }
}
