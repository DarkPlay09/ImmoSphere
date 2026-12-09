using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public sealed class SuspensionUtilisateurConfiguration : IEntityTypeConfiguration<SuspensionUtilisateurEntity>
{
    public void Configure(EntityTypeBuilder<SuspensionUtilisateurEntity> builder)
    {
        builder.ToTable("suspension_utilisateur");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_suspension_utilisateur").ValueGeneratedOnAdd();
        builder.Property(e => e.UtilisateurId).HasColumnName("id_utilisateur").IsRequired();
        builder.Property(e => e.Type).HasColumnName("type").HasMaxLength(20).IsRequired();
        builder.Property(e => e.Motif).HasColumnName("motif").HasMaxLength(ReglesModerationAdmin.LongueurMaxMotif).IsRequired();
        builder.Property(e => e.DateDebutUtc).HasColumnName("date_debut_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(e => e.DateFinUtc).HasColumnName("date_fin_utc").HasColumnType("timestamp with time zone");
        builder.Property(e => e.DateLeveeUtc).HasColumnName("date_levee_utc").HasColumnType("timestamp with time zone");
        builder.Property(e => e.AdminId).HasColumnName("id_admin");
        builder.Property(e => e.AdminLeveeId).HasColumnName("id_admin_levee");

        builder.HasOne(e => e.Utilisateur).WithMany().HasForeignKey(e => e.UtilisateurId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Admin).WithMany().HasForeignKey(e => e.AdminId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.AdminLevee).WithMany().HasForeignKey(e => e.AdminLeveeId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(e => new { e.UtilisateurId, e.DateLeveeUtc, e.DateFinUtc });
    }
}

public sealed class AvertissementUtilisateurConfiguration : IEntityTypeConfiguration<AvertissementUtilisateurEntity>
{
    public void Configure(EntityTypeBuilder<AvertissementUtilisateurEntity> builder)
    {
        builder.ToTable("avertissement_utilisateur");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_avertissement_utilisateur").ValueGeneratedOnAdd();
        builder.Property(e => e.UtilisateurId).HasColumnName("id_utilisateur").IsRequired();
        builder.Property(e => e.AdminId).HasColumnName("id_admin");
        builder.Property(e => e.Message).HasColumnName("message").HasMaxLength(ReglesModerationAdmin.LongueurMaxMotif).IsRequired();
        builder.Property(e => e.DateEnvoiUtc).HasColumnName("date_envoi_utc").HasColumnType("timestamp with time zone").IsRequired();

        builder.HasOne(e => e.Utilisateur).WithMany().HasForeignKey(e => e.UtilisateurId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Admin).WithMany().HasForeignKey(e => e.AdminId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(e => new { e.UtilisateurId, e.DateEnvoiUtc });
    }
}

public sealed class SignalementUtilisateurConfiguration : IEntityTypeConfiguration<SignalementUtilisateurEntity>
{
    public void Configure(EntityTypeBuilder<SignalementUtilisateurEntity> builder)
    {
        builder.ToTable("signalement_utilisateur");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_signalement_utilisateur").ValueGeneratedOnAdd();
        builder.Property(e => e.UtilisateurSignaleId).HasColumnName("id_utilisateur_signale").IsRequired();
        builder.Property(e => e.AuteurId).HasColumnName("id_utilisateur_auteur");
        builder.Property(e => e.Motif).HasColumnName("motif").HasMaxLength(ReglesModerationAdmin.LongueurMaxCodeMotif).IsRequired();
        builder.Property(e => e.Commentaire).HasColumnName("commentaire").HasMaxLength(ReglesModerationAdmin.LongueurMaxCommentaireSignalement);
        builder.Property(e => e.DateSignalement).HasColumnName("date_signalement").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(e => e.Statut).HasColumnName("statut").HasMaxLength(ReglesModerationAdmin.LongueurMaxStatutSignalement)
            .HasDefaultValue(ReglesModerationAdmin.StatutSignalementEnAttente).IsRequired();

        builder.HasOne(e => e.UtilisateurSignale).WithMany().HasForeignKey(e => e.UtilisateurSignaleId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Auteur).WithMany().HasForeignKey(e => e.AuteurId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(e => new { e.UtilisateurSignaleId, e.Statut });
        builder.HasIndex(e => new { e.Statut, e.DateSignalement });
    }
}

public sealed class SignalementBienConfiguration : IEntityTypeConfiguration<SignalementBienEntity>
{
    public void Configure(EntityTypeBuilder<SignalementBienEntity> builder)
    {
        builder.ToTable("signalement_bien");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_signalement_bien").ValueGeneratedOnAdd();
        builder.Property(e => e.BienId).HasColumnName("id_bien").IsRequired();
        builder.Property(e => e.AuteurId).HasColumnName("id_utilisateur_auteur");
        builder.Property(e => e.Motif).HasColumnName("motif").HasMaxLength(ReglesModerationAdmin.LongueurMaxCodeMotif).IsRequired();
        builder.Property(e => e.Commentaire).HasColumnName("commentaire").HasMaxLength(ReglesModerationAdmin.LongueurMaxCommentaireSignalement);
        builder.Property(e => e.DateSignalement).HasColumnName("date_signalement").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(e => e.Statut).HasColumnName("statut").HasMaxLength(ReglesModerationAdmin.LongueurMaxStatutSignalement)
            .HasDefaultValue(ReglesModerationAdmin.StatutSignalementEnAttente).IsRequired();
        builder.Property(e => e.MotifDecision).HasColumnName("motif_decision").HasMaxLength(ReglesModerationAdmin.LongueurMaxMotif);
        builder.Property(e => e.DateTraitementUtc).HasColumnName("date_traitement_utc").HasColumnType("timestamp with time zone");
        builder.Property(e => e.AdminId).HasColumnName("id_admin");

        builder.HasOne(e => e.Bien).WithMany().HasForeignKey(e => e.BienId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Auteur).WithMany().HasForeignKey(e => e.AuteurId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.Admin).WithMany().HasForeignKey(e => e.AdminId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(e => new { e.BienId, e.Statut });
        builder.HasIndex(e => new { e.Statut, e.DateSignalement });
    }
}

public sealed class DecisionModerationAvisConfiguration : IEntityTypeConfiguration<DecisionModerationAvisEntity>
{
    public void Configure(EntityTypeBuilder<DecisionModerationAvisEntity> builder)
    {
        builder.ToTable("decision_moderation_avis");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_decision_moderation_avis").ValueGeneratedOnAdd();
        builder.Property(e => e.AvisId).HasColumnName("id_avis").IsRequired();
        builder.HasIndex(e => e.AvisId).IsUnique();
        builder.Property(e => e.AuteurPrenom).HasColumnName("auteur_prenom").HasMaxLength(150).IsRequired();
        builder.Property(e => e.AuteurNom).HasColumnName("auteur_nom").HasMaxLength(150).IsRequired();
        builder.Property(e => e.AuteurRole).HasColumnName("auteur_role").HasMaxLength(60).IsRequired();
        builder.Property(e => e.EstAcheteurVerifie).HasColumnName("est_acheteur_verifie").IsRequired();
        builder.Property(e => e.ProfilEvalueNom).HasColumnName("profil_evalue_nom").HasMaxLength(200).IsRequired();
        builder.Property(e => e.ProfilEvalueType).HasColumnName("profil_evalue_type").HasMaxLength(30).IsRequired();
        builder.Property(e => e.Note).HasColumnName("note").IsRequired();
        builder.Property(e => e.Commentaire).HasColumnName("commentaire").HasMaxLength(2000);
        builder.Property(e => e.DatePublicationUtc).HasColumnName("date_publication_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(e => e.MotifPrincipal).HasColumnName("motif_principal").HasMaxLength(ReglesModerationAdmin.LongueurMaxCodeMotif).IsRequired();
        builder.Property(e => e.NombreSignalements).HasColumnName("nombre_signalements").IsRequired();
        builder.Property(e => e.DernierSignalementUtc).HasColumnName("dernier_signalement_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(e => e.MotifDecision).HasColumnName("motif_decision").HasMaxLength(ReglesModerationAdmin.LongueurMaxMotif).IsRequired();
        builder.Property(e => e.DateTraitementUtc).HasColumnName("date_traitement_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(e => e.AdminId).HasColumnName("id_admin");

        builder.HasOne(e => e.Admin).WithMany().HasForeignKey(e => e.AdminId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(e => e.DateTraitementUtc);
    }
}
