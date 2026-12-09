using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public class FaqTraductionConfiguration : IEntityTypeConfiguration<FaqTraductionEntity>
{
    private const int LongueurMaxCodeLangue = 5;

    public void Configure(EntityTypeBuilder<FaqTraductionEntity> builder)
    {
        builder.ToTable("faq_traduction");

        builder.HasKey(e => new { e.FaqId, e.CodeLangue });

        builder.Property(e => e.FaqId).HasColumnName("id_faq");
        builder.Property(e => e.CodeLangue).HasColumnName("code_langue").HasMaxLength(LongueurMaxCodeLangue).IsRequired();
        builder.Property(e => e.Titre).HasColumnName("titre").IsRequired();
        builder.Property(e => e.Libelle).HasColumnName("libelle");

        builder.HasOne(e => e.Faq)
            .WithMany(f => f.Traductions)
            .HasForeignKey(e => e.FaqId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
