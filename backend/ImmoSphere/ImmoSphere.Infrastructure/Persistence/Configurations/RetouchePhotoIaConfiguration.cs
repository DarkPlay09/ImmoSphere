using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public sealed class RetouchePhotoIaConfiguration : IEntityTypeConfiguration<RetouchePhotoIaEntity>
{
    public void Configure(EntityTypeBuilder<RetouchePhotoIaEntity> builder)
    {
        builder.ToTable("retouche_photo_ia");
        builder.HasKey(retouche => retouche.Id);

        builder.Property(retouche => retouche.Id).HasColumnName("id_retouche_photo_ia");
        builder.Property(retouche => retouche.PhotoSourceId).HasColumnName("id_photo_source");
        builder.Property(retouche => retouche.PhotoAccepteeId).HasColumnName("id_photo_acceptee");
        builder.Property(retouche => retouche.Statut)
            .HasColumnName("statut")
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.Property(retouche => retouche.CloudinaryTacheId)
            .HasColumnName("cloudinary_tache_id")
            .HasMaxLength(256);
        builder.Property(retouche => retouche.CloudinaryAssetSourceId)
            .HasColumnName("cloudinary_asset_source_id");
        builder.Property(retouche => retouche.CreeLeUtc).HasColumnName("cree_le_utc");
        builder.Property(retouche => retouche.ApercuExpireLeUtc).HasColumnName("apercu_expire_le_utc");

        // Garder le suivi de la tâche même si l’annonceur supprime l’une des photos.
        builder.HasOne(retouche => retouche.PhotoSource)
            .WithMany()
            .HasForeignKey(retouche => retouche.PhotoSourceId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(retouche => retouche.PhotoAcceptee)
            .WithMany()
            .HasForeignKey(retouche => retouche.PhotoAccepteeId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(retouche => retouche.CloudinaryTacheId).IsUnique();
        builder.HasIndex(retouche => retouche.PhotoAccepteeId).IsUnique();
    }
}
