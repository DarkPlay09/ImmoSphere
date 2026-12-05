using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public class NotaryConfiguration : IEntityTypeConfiguration<NotaryEntity>
{
    public void Configure(EntityTypeBuilder<NotaryEntity> builder)
    {
        builder.ToTable("notaire");
        builder.HasKey(n => n.UserId);
        builder.Property(n => n.UserId).HasColumnName("id_utilisateur").ValueGeneratedNever();
        builder.Property(n => n.ProvinceId).HasColumnName("id_province");
        builder.Property(n => n.IsVerified).HasColumnName("est_verifie").HasDefaultValue(false).IsConcurrencyToken();
        builder.Property(n => n.VerificationRequestId).HasColumnName("demande_verification_id").IsConcurrencyToken();
        builder.Property(n => n.Street).HasColumnName("rue");
        builder.Property(n => n.Number).HasColumnName("numero");
        builder.Property(n => n.Box).HasColumnName("boite");
        builder.Property(n => n.PostalCode).HasColumnName("code_postal");
        builder.Property(n => n.City).HasColumnName("localite");
        builder.Property(n => n.Description).HasColumnName("description");

        builder.HasOne(n => n.User)
            .WithOne()
            .HasForeignKey<NotaryEntity>(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(n => n.Province)
            .WithMany()
            .HasForeignKey(n => n.ProvinceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
