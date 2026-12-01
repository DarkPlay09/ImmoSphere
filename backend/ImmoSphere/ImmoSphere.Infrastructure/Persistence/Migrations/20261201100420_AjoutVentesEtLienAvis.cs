using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutVentesEtLienAvis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "id_vente",
                table: "avis",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "vente",
                columns: table => new
                {
                    id_vente = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    date_vente = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    id_bien = table.Column<int>(type: "integer", nullable: false),
                    id_acheteur = table.Column<int>(type: "integer", nullable: false),
                    id_vendeur = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vente", x => x.id_vente);
                    table.ForeignKey(
                        name: "FK_vente_bien_id_bien",
                        column: x => x.id_bien,
                        principalTable: "bien",
                        principalColumn: "id_bien",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_vente_utilisateur_id_acheteur",
                        column: x => x.id_acheteur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_vente_utilisateur_id_vendeur",
                        column: x => x.id_vendeur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_avis_id_vente",
                table: "avis",
                column: "id_vente",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_vente_id_acheteur",
                table: "vente",
                column: "id_acheteur");

            migrationBuilder.CreateIndex(
                name: "IX_vente_id_bien",
                table: "vente",
                column: "id_bien");

            migrationBuilder.CreateIndex(
                name: "IX_vente_id_vendeur",
                table: "vente",
                column: "id_vendeur");

            migrationBuilder.AddForeignKey(
                name: "FK_avis_vente_id_vente",
                table: "avis",
                column: "id_vente",
                principalTable: "vente",
                principalColumn: "id_vente",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_avis_vente_id_vente",
                table: "avis");

            migrationBuilder.DropTable(
                name: "vente");

            migrationBuilder.DropIndex(
                name: "IX_avis_id_vente",
                table: "avis");

            migrationBuilder.DropColumn(
                name: "id_vente",
                table: "avis");
        }
    }
}
