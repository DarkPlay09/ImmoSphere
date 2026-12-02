using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEtatCommercialBien : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "date_fin_option",
                table: "bien",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "etat_commercial_modifie_le_utc",
                table: "bien",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "historique_etat_commercial_bien",
                columns: table => new
                {
                    id_historique = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_bien = table.Column<int>(type: "integer", nullable: false),
                    id_auteur = table.Column<int>(type: "integer", nullable: true),
                    ancien_etat = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    nouvel_etat = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ancienne_date_fin_option = table.Column<DateOnly>(type: "date", nullable: true),
                    nouvelle_date_fin_option = table.Column<DateOnly>(type: "date", nullable: true),
                    modifie_le_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historique_etat_commercial_bien", x => x.id_historique);
                    table.ForeignKey(
                        name: "FK_historique_etat_commercial_bien_bien_id_bien",
                        column: x => x.id_bien,
                        principalTable: "bien",
                        principalColumn: "id_bien",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_historique_etat_commercial_bien_utilisateur_id_auteur",
                        column: x => x.id_auteur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_etat_vente_libelle",
                table: "etat_vente",
                column: "libelle",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_historique_etat_commercial_bien_id_auteur",
                table: "historique_etat_commercial_bien",
                column: "id_auteur");

            migrationBuilder.CreateIndex(
                name: "IX_historique_etat_commercial_bien_id_bien_modifie_le_utc",
                table: "historique_etat_commercial_bien",
                columns: new[] { "id_bien", "modifie_le_utc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "historique_etat_commercial_bien");

            migrationBuilder.DropIndex(
                name: "IX_etat_vente_libelle",
                table: "etat_vente");

            migrationBuilder.DropColumn(
                name: "date_fin_option",
                table: "bien");

            migrationBuilder.DropColumn(
                name: "etat_commercial_modifie_le_utc",
                table: "bien");
        }
    }
}
