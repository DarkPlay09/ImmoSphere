using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public class NotaryLanguageConfiguration : IEntityTypeConfiguration<NotaryLanguageEntity>
{
    public void Configure(EntityTypeBuilder<NotaryLanguageEntity> builder)
    {
        builder.ToTable("notaire_langue");
        builder.HasKey(l => new { l.NotaryId, l.Code });
        builder.Property(l => l.NotaryId).HasColumnName("id_utilisateur");
        builder.Property(l => l.Code).HasColumnName("code_langue").HasMaxLength(2);

        builder.HasOne(l => l.Notary)
            .WithMany(n => n.Languages)
            .HasForeignKey(l => l.NotaryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
