using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

/// <summary>Configuration EF Core de la table <c>signalement_avis</c>.</summary>
public class SignalementAvisConfiguration : IEntityTypeConfiguration<SignalementAvisEntity>
{
    public void Configure(EntityTypeBuilder<SignalementAvisEntity> builder)
    {
        builder.ToTable("signalement_avis");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_signalement_avis").ValueGeneratedOnAdd();

        // Suppression en cascade lorsque l'auteur supprime son avis (UC 13).
        builder.Property(e => e.AvisId).HasColumnName("id_avis").IsRequired();
        builder.HasOne(e => e.Avis)
            .WithMany()
            .HasForeignKey(e => e.AvisId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(e => e.AuteurId).HasColumnName("id_utilisateur_auteur").IsRequired();
        builder.HasOne(e => e.Auteur)
            .WithMany()
            .HasForeignKey(e => e.AuteurId)
            .OnDelete(DeleteBehavior.Cascade);

        // Un même avis ne peut être signalé qu'une seule fois par la même personne (gère la course).
        builder.HasIndex(e => new { e.AvisId, e.AuteurId }).IsUnique();

        // Index de consultation pour la future modération administrateur (UC 34).
        builder.HasIndex(e => new { e.Statut, e.DateSignalement });

        builder.Property(e => e.Motif)
            .HasColumnName("motif")
            .HasMaxLength(ReferentielSignalementAvis.LongueurMaxMotif)
            .IsRequired();

        builder.Property(e => e.Commentaire)
            .HasColumnName("commentaire")
            .HasMaxLength(ReferentielSignalementAvis.LongueurMaxCommentaire);

        builder.Property(e => e.DateSignalement)
            .HasColumnName("date_signalement")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(e => e.Statut)
            .HasColumnName("statut")
            .HasMaxLength(ReferentielSignalementAvis.LongueurMaxStatut)
            .HasDefaultValue(ReferentielSignalementAvis.StatutEnAttente)
            .IsRequired();
    }
}
