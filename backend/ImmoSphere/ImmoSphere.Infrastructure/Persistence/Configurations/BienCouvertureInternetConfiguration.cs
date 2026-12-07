using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public sealed class BienCouvertureInternetConfiguration
    : IEntityTypeConfiguration<BienCouvertureInternetEntity>
{
    public void Configure(EntityTypeBuilder<BienCouvertureInternetEntity> builder)
    {
        builder.ToTable("bien_couverture_internet", table =>
        {
            table.HasCheckConstraint(
                "CK_bien_couverture_internet_operateur",
                "operateur IN ('proximus', 'voo', 'wyre')");
            table.HasCheckConstraint(
                "CK_bien_couverture_internet_statut",
                "statut IN ('couverture_detectee', 'aucun_resultat')");
            table.HasCheckConstraint(
                "CK_bien_couverture_internet_debits",
                """
                descendant_min_mbps >= 0 AND descendant_max_mbps >= 0
                AND montant_min_mbps >= 0 AND montant_max_mbps >= 0
                AND descendant_min_mbps <= descendant_max_mbps
                AND montant_min_mbps <= montant_max_mbps
                """);
            table.HasCheckConstraint(
                "CK_bien_couverture_internet_aucun_resultat",
                """
                statut <> 'aucun_resultat' OR (
                    type_reseau IS NULL AND technologie IS NULL
                    AND descendant_min_mbps IS NULL AND descendant_max_mbps IS NULL
                    AND montant_min_mbps IS NULL AND montant_max_mbps IS NULL
                )
                """);
        });

        builder.HasKey(e => new { e.BienId, e.Operateur });
        builder.Property(e => e.BienId).HasColumnName("id_bien");
        builder.Property(e => e.Operateur).HasColumnName("operateur").HasMaxLength(20).IsRequired();
        builder.Property(e => e.Statut).HasColumnName("statut").HasMaxLength(20).IsRequired();
        builder.Property(e => e.TypeReseau).HasColumnName("type_reseau");
        builder.Property(e => e.Technologie).HasColumnName("technologie");
        builder.Property(e => e.DescendantMinMbps).HasColumnName("descendant_min_mbps").HasPrecision(12, 3);
        builder.Property(e => e.DescendantMaxMbps).HasColumnName("descendant_max_mbps").HasPrecision(12, 3);
        builder.Property(e => e.MontantMinMbps).HasColumnName("montant_min_mbps").HasPrecision(12, 3);
        builder.Property(e => e.MontantMaxMbps).HasColumnName("montant_max_mbps").HasPrecision(12, 3);
        builder.Property(e => e.VerifieLeUtc).HasColumnName("verifie_le_utc").HasColumnType("timestamp with time zone");

        builder.HasOne(e => e.Bien)
            .WithMany(b => b.CouverturesInternet)
            .HasForeignKey(e => e.BienId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
