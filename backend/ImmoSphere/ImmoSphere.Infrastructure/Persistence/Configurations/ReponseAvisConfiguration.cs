using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public class ReponseAvisConfiguration : IEntityTypeConfiguration<ReponseAvisEntity>
{
    public void Configure(EntityTypeBuilder<ReponseAvisEntity> builder)
    {
        builder.ToTable("reponse_avis");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_reponse_avis").ValueGeneratedOnAdd();

        // Une seule réponse officielle par avis : l'index unique protège contre deux envois simultanés.
        builder.Property(e => e.AvisId).HasColumnName("id_avis").IsRequired();
        builder.HasIndex(e => e.AvisId).IsUnique();
        builder.HasOne(e => e.Avis)
            .WithOne()
            .HasForeignKey<ReponseAvisEntity>(e => e.AvisId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(e => e.AuteurId).HasColumnName("id_utilisateur_auteur");
        builder.HasOne(e => e.Auteur)
            .WithMany()
            .HasForeignKey(e => e.AuteurId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Property(e => e.Texte)
            .HasColumnName("texte")
            .HasMaxLength(ReferentielAvisGestion.LongueurMaxReponse)
            .IsRequired();

        builder.Property(e => e.DatePublication)
            .HasColumnName("date_publication")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(e => e.DateModification)
            .HasColumnName("date_modification")
            .HasColumnType("timestamp with time zone");
    }
}
