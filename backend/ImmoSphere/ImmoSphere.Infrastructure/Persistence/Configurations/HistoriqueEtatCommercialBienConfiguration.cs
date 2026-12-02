using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public sealed class HistoriqueEtatCommercialBienConfiguration
    : IEntityTypeConfiguration<HistoriqueEtatCommercialBienEntity>
{
    public void Configure(
        EntityTypeBuilder<HistoriqueEtatCommercialBienEntity> builder)
    {
        builder.ToTable("historique_etat_commercial_bien");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id_historique")
            .ValueGeneratedOnAdd();

        builder.Property(e => e.BienId)
            .HasColumnName("id_bien")
            .IsRequired();

        builder.Property(e => e.AuteurId)
            .HasColumnName("id_auteur");

        builder.Property(e => e.AncienEtat)
            .HasColumnName("ancien_etat")
            .HasMaxLength(100);

        builder.Property(e => e.NouvelEtat)
            .HasColumnName("nouvel_etat")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(e => e.AncienneDateFinOption)
            .HasColumnName("ancienne_date_fin_option")
            .HasColumnType("date");

        builder.Property(e => e.NouvelleDateFinOption)
            .HasColumnName("nouvelle_date_fin_option")
            .HasColumnType("date");

        builder.Property(e => e.ModifieLeUtc)
            .HasColumnName("modifie_le_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne(e => e.Bien)
            .WithMany(b => b.HistoriqueEtatsCommerciaux)
            .HasForeignKey(e => e.BienId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Auteur)
            .WithMany()
            .HasForeignKey(e => e.AuteurId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new
        {
            e.BienId,
            e.ModifieLeUtc
        });
    }
}