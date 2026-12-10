using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public sealed class DecisionDemandeProConfiguration : IEntityTypeConfiguration<DecisionDemandeProEntity>
{
    public void Configure(EntityTypeBuilder<DecisionDemandeProEntity> builder)
    {
        builder.ToTable("decision_demande_pro");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_decision_demande_pro").ValueGeneratedOnAdd();
        builder.Property(e => e.TypeDemande).HasColumnName("type_demande").HasMaxLength(ReglesDemandesPro.LongueurMaxStatut).IsRequired();
        builder.Property(e => e.Reference).HasColumnName("reference").HasMaxLength(ReglesDemandesPro.LongueurMaxReference).IsRequired();
        builder.Property(e => e.DemandeurId).HasColumnName("id_demandeur");
        builder.Property(e => e.EntiteNom).HasColumnName("entite_nom").HasMaxLength(200).IsRequired();
        builder.Property(e => e.Localite).HasColumnName("localite").HasMaxLength(150);
        builder.Property(e => e.CodePostal).HasColumnName("code_postal").HasMaxLength(10);
        builder.Property(e => e.DateDemandeUtc).HasColumnName("date_demande_utc").HasColumnType("timestamp with time zone");
        builder.Property(e => e.Statut).HasColumnName("statut").HasMaxLength(ReglesDemandesPro.LongueurMaxStatut).IsRequired();
        builder.Property(e => e.Motif).HasColumnName("motif").HasMaxLength(ReglesModerationAdmin.LongueurMaxMotif);
        builder.Property(e => e.DateDecisionUtc).HasColumnName("date_decision_utc").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(e => e.AdminId).HasColumnName("id_admin");

        builder.HasOne(e => e.Demandeur).WithMany().HasForeignKey(e => e.DemandeurId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.Admin).WithMany().HasForeignKey(e => e.AdminId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(e => new { e.TypeDemande, e.Reference }).IsUnique();
        builder.HasIndex(e => new { e.Statut, e.DateDecisionUtc });
    }
}

public sealed class JustificatifDemandeProConfiguration : IEntityTypeConfiguration<JustificatifDemandeProEntity>
{
    public void Configure(EntityTypeBuilder<JustificatifDemandeProEntity> builder)
    {
        builder.ToTable("justificatif_demande_pro");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_justificatif_demande_pro").ValueGeneratedOnAdd();
        builder.Property(e => e.TypeDemande).HasColumnName("type_demande").HasMaxLength(ReglesDemandesPro.LongueurMaxStatut).IsRequired();
        builder.Property(e => e.Reference).HasColumnName("reference").HasMaxLength(ReglesDemandesPro.LongueurMaxReference).IsRequired();
        builder.Property(e => e.NomFichier).HasColumnName("nom_fichier").HasMaxLength(ReglesDemandesPro.LongueurMaxNomFichier).IsRequired();
        builder.Property(e => e.TypeContenu).HasColumnName("type_contenu").HasMaxLength(ReglesDemandesPro.LongueurMaxTypeContenu).IsRequired();
        builder.Property(e => e.Taille).HasColumnName("taille").IsRequired();
        builder.Property(e => e.Contenu).HasColumnName("contenu").IsRequired();
        builder.Property(e => e.DateDepotUtc).HasColumnName("date_depot_utc").HasColumnType("timestamp with time zone").IsRequired();

        builder.HasIndex(e => new { e.TypeDemande, e.Reference });
    }
}
