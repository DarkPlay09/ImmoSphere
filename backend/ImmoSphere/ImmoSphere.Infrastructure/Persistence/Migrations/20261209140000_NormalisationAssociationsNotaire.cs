using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    public partial class NormalisationAssociationsNotaire : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "statut_association_notaire",
                columns: table => new
                {
                    id_statut = table.Column<int>(type: "integer", nullable: false),
                    libelle = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_statut_association_notaire", x => x.id_statut);
                });

            migrationBuilder.CreateIndex(
                name: "IX_statut_association_notaire_libelle",
                table: "statut_association_notaire",
                column: "libelle",
                unique: true);

            // Données métier indispensables, même si le seeder de démonstration est désactivé.
            migrationBuilder.InsertData(
                table: "statut_association_notaire",
                columns: new[] { "id_statut", "libelle" },
                values: new object[,]
                {
                    { 1, "Demandé" },
                    { 2, "Accepté" },
                    { 3, "Refusé" },
                    { 4, "Expiré" }
                });

            migrationBuilder.DropIndex(
                name: "UX_demande_association_notaire_pending",
                table: "demande_association_notaire");

            migrationBuilder.RenameTable(
                name: "demande_association_notaire",
                newName: "association_notaire");

            migrationBuilder.RenameColumn(
                name: "id_demande",
                table: "association_notaire",
                newName: "id_association");

            migrationBuilder.RenameIndex(
                name: "IX_demande_association_notaire_id_bien",
                table: "association_notaire",
                newName: "IX_association_notaire_id_bien");
            migrationBuilder.RenameIndex(
                name: "IX_demande_association_notaire_id_notaire",
                table: "association_notaire",
                newName: "IX_association_notaire_id_notaire");

            // PostgreSQL conserve les noms des contraintes après un renommage de table.
            migrationBuilder.Sql("""
                ALTER TABLE association_notaire RENAME CONSTRAINT "PK_demande_association_notaire" TO "PK_association_notaire";
                ALTER TABLE association_notaire RENAME CONSTRAINT "FK_demande_association_notaire_bien_id_bien" TO "FK_association_notaire_bien_id_bien";
                ALTER TABLE association_notaire RENAME CONSTRAINT "FK_demande_association_notaire_notaire_id_notaire" TO "FK_association_notaire_notaire_id_notaire";
                ALTER TABLE association_notaire RENAME CONSTRAINT "FK_demande_association_notaire_utilisateur_id_utilisateur" TO "FK_association_notaire_utilisateur_id_utilisateur";
                """);

            migrationBuilder.AddColumn<int>(
                name: "id_statut",
                table: "association_notaire",
                type: "integer",
                nullable: true);

            // Un statut inconnu provoque un échec de la migration, plutôt qu'une conversion silencieuse.
            migrationBuilder.Sql("""
                UPDATE association_notaire
                SET id_statut = CASE statut
                    WHEN 'pending' THEN 1
                    WHEN 'accepted' THEN 2
                    WHEN 'refused' THEN 3
                    WHEN 'expired' THEN 4
                END;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "id_statut",
                table: "association_notaire",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.DropColumn(name: "statut", table: "association_notaire");

            migrationBuilder.CreateIndex(
                name: "IX_association_notaire_id_statut",
                table: "association_notaire",
                column: "id_statut");
            migrationBuilder.CreateIndex(
                name: "UX_association_notaire_active",
                table: "association_notaire",
                columns: new[] { "id_utilisateur", "id_bien" },
                unique: true,
                filter: "id_statut IN (1, 2)");

            migrationBuilder.AddForeignKey(
                name: "FK_association_notaire_statut_association_notaire_id_statut",
                table: "association_notaire",
                column: "id_statut",
                principalTable: "statut_association_notaire",
                principalColumn: "id_statut",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_association_notaire_statut_association_notaire_id_statut",
                table: "association_notaire");
            migrationBuilder.DropIndex(name: "IX_association_notaire_id_statut", table: "association_notaire");
            migrationBuilder.DropIndex(name: "UX_association_notaire_active", table: "association_notaire");

            migrationBuilder.AddColumn<string>(
                name: "statut",
                table: "association_notaire",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE association_notaire
                SET statut = CASE id_statut
                    WHEN 1 THEN 'pending'
                    WHEN 2 THEN 'accepted'
                    WHEN 3 THEN 'refused'
                    WHEN 4 THEN 'expired'
                END;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "statut",
                table: "association_notaire",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.DropColumn(name: "id_statut", table: "association_notaire");
            migrationBuilder.DropTable(name: "statut_association_notaire");

            migrationBuilder.Sql("""
                ALTER TABLE association_notaire RENAME CONSTRAINT "PK_association_notaire" TO "PK_demande_association_notaire";
                ALTER TABLE association_notaire RENAME CONSTRAINT "FK_association_notaire_bien_id_bien" TO "FK_demande_association_notaire_bien_id_bien";
                ALTER TABLE association_notaire RENAME CONSTRAINT "FK_association_notaire_notaire_id_notaire" TO "FK_demande_association_notaire_notaire_id_notaire";
                ALTER TABLE association_notaire RENAME CONSTRAINT "FK_association_notaire_utilisateur_id_utilisateur" TO "FK_demande_association_notaire_utilisateur_id_utilisateur";
                """);

            migrationBuilder.RenameColumn(name: "id_association", table: "association_notaire", newName: "id_demande");
            migrationBuilder.RenameIndex(name: "IX_association_notaire_id_bien", table: "association_notaire", newName: "IX_demande_association_notaire_id_bien");
            migrationBuilder.RenameIndex(name: "IX_association_notaire_id_notaire", table: "association_notaire", newName: "IX_demande_association_notaire_id_notaire");
            migrationBuilder.RenameTable(name: "association_notaire", newName: "demande_association_notaire");

            migrationBuilder.CreateIndex(
                name: "UX_demande_association_notaire_pending",
                table: "demande_association_notaire",
                columns: new[] { "id_utilisateur", "id_bien" },
                unique: true,
                filter: "statut = 'pending'");
        }
    }
}
