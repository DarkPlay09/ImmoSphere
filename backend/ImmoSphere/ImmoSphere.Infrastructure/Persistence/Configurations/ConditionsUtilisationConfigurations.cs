using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public sealed class VersionConditionsUtilisationConfiguration : IEntityTypeConfiguration<VersionConditionsUtilisationEntity>
{
    public void Configure(EntityTypeBuilder<VersionConditionsUtilisationEntity> builder)
    {
        builder.ToTable("version_conditions_utilisation");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_version_conditions_utilisation").ValueGeneratedOnAdd();
        builder.Property(e => e.DateCreationUtc).HasColumnName("date_creation_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(e => e.DateModificationUtc).HasColumnName("date_modification_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(e => e.DatePublicationUtc).HasColumnName("date_publication_utc").HasColumnType("timestamp with time zone");
        builder.Property(e => e.AuteurId).HasColumnName("id_auteur");
        builder.Property(e => e.PublieParId).HasColumnName("id_publie_par");

        builder.HasOne(e => e.Auteur).WithMany().HasForeignKey(e => e.AuteurId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.PubliePar).WithMany().HasForeignKey(e => e.PublieParId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(e => e.DatePublicationUtc);
    }
}

public sealed class TraductionConditionsUtilisationConfiguration : IEntityTypeConfiguration<TraductionConditionsUtilisationEntity>
{
    private const int LongueurMaxCodeLangue = 5;

    public void Configure(EntityTypeBuilder<TraductionConditionsUtilisationEntity> builder)
    {
        builder.ToTable("traduction_conditions_utilisation");
        builder.HasKey(e => new { e.VersionId, e.CodeLangue });
        builder.Property(e => e.VersionId).HasColumnName("id_version_conditions_utilisation");
        builder.Property(e => e.CodeLangue).HasColumnName("code_langue").HasMaxLength(LongueurMaxCodeLangue).IsRequired();
        builder.Property(e => e.Contenu).HasColumnName("contenu").IsRequired();

        builder.HasOne(e => e.Version)
            .WithMany(v => v.Traductions)
            .HasForeignKey(e => e.VersionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
