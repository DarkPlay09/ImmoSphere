using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public class Vue360Configuration : IEntityTypeConfiguration<Vue360Entity>
{
    public void Configure(EntityTypeBuilder<Vue360Entity> builder)
    {
        builder.ToTable("vue_360");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id)
            .HasColumnName("id_vue_360")
            .ValueGeneratedOnAdd();
        builder.Property(e => e.Libelle)
            .HasColumnName("libelle")
            .IsRequired();
        builder.Property(e => e.Chemin)
            .HasColumnName("chemin")
            .IsRequired();
        builder.Property(e => e.Ordre)
            .HasColumnName("ordre")
            .IsRequired();
        builder.Property(e => e.TexteAlternatif)
            .HasColumnName("texte_alternatif")
            .IsRequired();
        builder.Property(e => e.Surface)
            .HasColumnName("surface")
            .HasPrecision(10, 2);

        builder.Property(e => e.BienId)
            .HasColumnName("id_bien")
            .IsRequired();
        builder.HasOne(e => e.Bien)
            .WithMany(e => e.Vues360)
            .HasForeignKey(e => e.BienId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.BienId, e.Ordre })
            .IsUnique();
    }
}
