using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public sealed class DocumentAdditionnelBienConfiguration : IEntityTypeConfiguration<DocumentAdditionnelBienEntity>
{
    public void Configure(EntityTypeBuilder<DocumentAdditionnelBienEntity> builder)
    {
        builder.ToTable("document_additionnel_bien");
        builder.HasKey(document => document.Id);
        builder.Property(document => document.Id).HasColumnName("id_document").ValueGeneratedOnAdd();
        builder.Property(document => document.BienId).HasColumnName("id_bien").IsRequired();
        builder.Property(document => document.Nom).HasColumnName("nom").HasMaxLength(255).IsRequired();
        builder.Property(document => document.Chemin).HasColumnName("chemin").IsRequired();
        builder.Property(document => document.TypeMime).HasColumnName("type_mime").HasMaxLength(100).IsRequired();
        builder.Property(document => document.TailleOctets).HasColumnName("taille_octets").IsRequired();
        builder.Property(document => document.Ordre).HasColumnName("ordre").IsRequired();
        builder.HasIndex(document => new { document.BienId, document.Ordre });
        builder.HasOne(document => document.Bien)
            .WithMany(bien => bien.DocumentsAdditionnels)
            .HasForeignKey(document => document.BienId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
