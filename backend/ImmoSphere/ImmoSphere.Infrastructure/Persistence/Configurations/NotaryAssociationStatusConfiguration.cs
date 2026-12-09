using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public class NotaryAssociationStatusConfiguration : IEntityTypeConfiguration<NotaryAssociationStatusEntity>
{
    public void Configure(EntityTypeBuilder<NotaryAssociationStatusEntity> builder)
    {
        builder.ToTable("statut_association_notaire");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_statut").ValueGeneratedNever();
        builder.Property(e => e.Libelle).HasColumnName("libelle").IsRequired();
        builder.HasIndex(e => e.Libelle).IsUnique();
    }
}
