using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public class BienConfiguration : IEntityTypeConfiguration<BienEntity>
{
    public void Configure(EntityTypeBuilder<BienEntity> builder)
    {
        builder.ToTable("bien", table =>
        {
            table.HasCheckConstraint(
                "CK_bien_statut_publication",
                """
                statut_publication IN (
                    'Brouillon',
                    'Publiee',
                    'Retiree',
                    'RetireeParModeration'
                )
                """);

            table.HasCheckConstraint(
                "CK_bien_annonce_publiee_datee",
                """
                statut_publication <> 'Publiee'
                OR date_publication IS NOT NULL
                """);

            table.HasCheckConstraint(
                "CK_bien_valeurs_positives",
                """
                (prix IS NULL OR prix > 0)
                AND (surface_hab IS NULL OR surface_hab > 0)
                AND (surface_jard IS NULL OR surface_jard > 0)
                AND (surface_terrain IS NULL OR surface_terrain > 0)
                AND (surface_terrasse IS NULL OR surface_terrasse > 0)
                """);
        });

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_bien").ValueGeneratedOnAdd();
        builder.Property(e => e.Titre)
            .HasColumnName("titre")
            .HasMaxLength(150);
        builder.Property(e => e.Description).HasColumnName("description");
        builder.Property(e => e.Rue).HasColumnName("rue");
        builder.Property(e => e.IdentifiantAdresseBest).HasColumnName("identifiant_adresse_best");
        builder.Property(e => e.CodeInsCommune).HasColumnName("code_ins_commune").HasMaxLength(5);
        builder.Property(e => e.AdresseLatitude).HasColumnName("adresse_latitude");
        builder.Property(e => e.AdresseLongitude).HasColumnName("adresse_longitude");
        builder.Property(e => e.Numero).HasColumnName("numero");
        builder.Property(e => e.CodePostal).HasColumnName("code_postal");
        builder.Property(e => e.Localite).HasColumnName("localite");
        builder.Property(e => e.AnneeConstr).HasColumnName("annee_constr");
        builder.Property(e => e.ConsEnergie).HasColumnName("cons_energie").HasPrecision(18, 2);
        builder.Property(e => e.NumPeb).HasColumnName("num_peb");
        builder.Property(e => e.CheminPeb).HasColumnName("chemin_peb");
        builder.Property(e => e.Prix).HasColumnName("prix").HasPrecision(18, 2);
        builder.Property(e => e.Etage).HasColumnName("etage");
        builder.Property(e => e.Boite).HasColumnName("boite");
        builder.Property(e => e.SurfaceHab).HasColumnName("surface_hab").HasPrecision(18, 2);
        builder.Property(e => e.SurfaceJard).HasColumnName("surface_jard").HasPrecision(18, 2);
        builder.Property(e => e.SurfaceTerrain).HasColumnName("surface_terrain").HasPrecision(18, 2);
        builder.Property(e => e.SurfaceTerrasse).HasColumnName("surface_terrasse").HasPrecision(18, 2);
        builder.Property(e => e.NbChambres).HasColumnName("nb_chambres");
        builder.Property(e => e.NbSdb).HasColumnName("nb_sdb");
        builder.Property(e => e.NbToilettes).HasColumnName("nb_toilettes");
        builder.Property(e => e.NbEtage).HasColumnName("nb_etage");
        builder.Property(e => e.AGarage).HasColumnName("a_garage");
        builder.Property(e => e.AParking).HasColumnName("a_parking");
        builder.Property(e => e.AJardin).HasColumnName("a_jardin");
        builder.Property(e => e.ATerrasse).HasColumnName("a_terrasse");
        builder.Property(e => e.ABalcon).HasColumnName("a_balcon");
        builder.Property(e => e.ACave).HasColumnName("a_cave");
        builder.Property(e => e.AGrenier).HasColumnName("a_grenier");
        builder.Property(e => e.AAscenseur).HasColumnName("a_ascenseur");
        builder.Property(e => e.APiscine).HasColumnName("a_piscine");
        builder.Property(e => e.ACheminee).HasColumnName("a_cheminee");
        builder.Property(e => e.StatutPublication).HasColumnName("statut_publication")
            .HasConversion<string>()
            .HasMaxLength(30)
            .HasDefaultValue(StatutAnnonce.Brouillon)
            .IsRequired();
        builder.Property(e => e.DatePublication)
            .HasColumnName("date_publication")
            .HasColumnType("timestamp with time zone");
        builder.Property(e => e.EstAdresseConfidentielle).HasColumnName("est_adresse_confidentielle");

        // Associations et clés étrangères
        builder.Property(e => e.TypeBienId)
            .HasColumnName("id_type")
            .IsRequired();
        builder.HasOne(e => e.TypeBien)
            .WithMany(e => e.Biens)
            .HasForeignKey(e => e.TypeBienId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.PebBienId).HasColumnName("id_peb");
        builder.HasOne(e => e.PebBien)
            .WithMany(e => e.Biens)
            .HasForeignKey(e => e.PebBienId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.TypeTransactionId)
            .HasColumnName("id_transaction")
            .IsRequired();
        builder.HasOne(e => e.TypeTransaction)
            .WithMany(e => e.Biens)
            .HasForeignKey(e => e.TypeTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.EtatId).HasColumnName("id_etat");
        builder.HasOne(e => e.Etat)
            .WithMany(e => e.Biens)
            .HasForeignKey(e => e.EtatId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.EtatVenteId).HasColumnName("id_etat_vente");
        builder.HasOne(e => e.EtatVente)
            .WithMany(e => e.Biens)
            .HasForeignKey(e => e.EtatVenteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.TypeConfigurationId).HasColumnName("id_configuration");
        builder.HasOne(e => e.TypeConfiguration)
            .WithMany(e => e.Biens)
            .HasForeignKey(e => e.TypeConfigurationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.ProvinceId).HasColumnName("id_province");
        builder.HasOne(e => e.Province)
            .WithMany(e => e.Biens)
            .HasForeignKey(e => e.ProvinceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.TypeChauffageId).HasColumnName("id_chauffage");
        builder.HasOne(e => e.TypeChauffage)
            .WithMany(e => e.Biens)
            .HasForeignKey(e => e.TypeChauffageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.AnnonceurId)
            .HasColumnName("id_annonceur")
            .IsRequired();
        builder.HasOne(e => e.Annonceur)
            .WithMany(e => e.AnnoncesGerees)
            .HasForeignKey(e => e.AnnonceurId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => e.AnnonceurId);
        builder.Property(e => e.DateFinOption).HasColumnName("date_fin_option").HasColumnType("date");
        builder.Property(e => e.EtatCommercialModifieLeUtc).HasColumnName("etat_commercial_modifie_le_utc").HasColumnType("timestamp with time zone");
    }
}
