using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations;

public partial class InitializeNotaryProfiles : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // L'adresse professionnelle est complétée après l'inscription.
        migrationBuilder.AlterColumn<int>(name: "id_province", table: "notaire",
            type: "integer", nullable: true, oldClrType: typeof(int), oldType: "integer");

        // Rattraper les comptes notaires existants sans profil, sans écraser leurs données.
        migrationBuilder.Sql("""
            INSERT INTO notaire (id_utilisateur, est_verifie)
            SELECT u.id_utilisateur, false
            FROM utilisateur u
            WHERE EXISTS (
                SELECT 1 FROM "AspNetUserRoles" ur
                JOIN "AspNetRoles" r ON r."Id" = ur."RoleId"
                WHERE ur."UserId" = u.identity_user_id AND r."Name" = 'Notaire'
            )
            ON CONFLICT (id_utilisateur) DO NOTHING;
            """);

        // Matérialiser le statut BCE qui était auparavant calculé dans les repositories.
        migrationBuilder.Sql("""
            UPDATE notaire n
            SET est_verifie = true, demande_verification_id = NULL
            FROM utilisateur u
            JOIN "AspNetUsers" a ON a."Id" = u.identity_user_id
            WHERE n.id_utilisateur = u.id_utilisateur
                AND u.notary_bce_number IS NOT NULL AND u.notary_bce_number <> ''
                AND a."EmailConfirmed" = true
                AND EXISTS (
                    SELECT 1 FROM "AspNetUserRoles" ur
                    JOIN "AspNetRoles" r ON r."Id" = ur."RoleId"
                    WHERE ur."UserId" = a."Id" AND r."Name" = 'Notaire'
                );
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Ne pas supprimer de profils ni inventer de province lors d'un rollback.
        migrationBuilder.Sql("""
            DO $$ BEGIN
                IF EXISTS (SELECT 1 FROM notaire WHERE id_province IS NULL) THEN
                    RAISE EXCEPTION 'Complétez la province des notaires avant le rollback.';
                END IF;
            END $$;
            """);
        migrationBuilder.AlterColumn<int>(name: "id_province", table: "notaire",
            type: "integer", nullable: false, oldClrType: typeof(int), oldType: "integer", oldNullable: true);
    }
}
