using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public class VenteConfiguration : IEntityTypeConfiguration<VenteEntity>
{
    public void Configure(EntityTypeBuilder<VenteEntity> builder)
    {
        builder.ToTable("vente");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_vente").ValueGeneratedOnAdd();
        builder.Property(e => e.DateVente)
            .HasColumnName("date_vente")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        // Associations et clés étrangères
        builder.Property(e => e.BienId).HasColumnName("id_bien");
        builder.HasOne(e => e.Bien)
            .WithMany()
            .HasForeignKey(e => e.BienId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.AcheteurId).HasColumnName("id_acheteur");
        builder.HasOne(e => e.Acheteur)
            .WithMany()
            .HasForeignKey(e => e.AcheteurId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.VendeurId).HasColumnName("id_vendeur");
        builder.HasOne(e => e.Vendeur)
            .WithMany()
            .HasForeignKey(e => e.VendeurId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
