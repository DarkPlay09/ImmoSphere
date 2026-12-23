using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImmoSphere.Infrastructure.Persistence.Configurations;

public class UtilisateurConfiguration : IEntityTypeConfiguration<UtilisateurEntity>
{
    public void Configure(EntityTypeBuilder<UtilisateurEntity> builder)
    {
        builder.ToTable("utilisateur");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id_utilisateur").ValueGeneratedOnAdd();
        builder.Property(e => e.Nom).HasColumnName("nom").IsRequired();
        builder.Property(e => e.Prenom).HasColumnName("prenom").IsRequired();
        builder.Property(e => e.IdentityUserId)
            .HasColumnName("identity_user_id")
            .HasMaxLength(450)
            .IsRequired();

        builder.HasIndex(e => e.IdentityUserId).IsUnique();
        builder.HasOne(e => e.IdentityUser)
            .WithOne()
            .HasForeignKey<UtilisateurEntity>(e => e.IdentityUserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Property(e => e.NotaryBceNumber).HasColumnName("notary_bce_number").HasMaxLength(10);
        builder.Property(e => e.NumeroEntreprise).HasColumnName("numero_entreprise").HasMaxLength(64);
        builder.Property(e => e.NumeroAgrement).HasColumnName("numero_agrement").HasMaxLength(64);
        builder.Property(e => e.LanguePreferee)
            .HasColumnName("langue_preferee")
            .HasMaxLength(2)
            .HasDefaultValue("fr")
            .IsRequired();
        builder.Property(e => e.Telephone).HasColumnName("telephone");
        builder.Property(e => e.PhotoProfil).HasColumnName("photo_profil");
        builder.Property(e => e.DateInscription)
            .HasColumnName("date_inscription")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()");

        // Associations et clés étrangères
        builder.Property(e => e.AgenceId).HasColumnName("id_agence");
        builder.HasOne(e => e.Agence)
            .WithMany(e => e.Membres)
            .HasForeignKey(e => e.AgenceId)
            .OnDelete(DeleteBehavior.Restrict);

    }
}
