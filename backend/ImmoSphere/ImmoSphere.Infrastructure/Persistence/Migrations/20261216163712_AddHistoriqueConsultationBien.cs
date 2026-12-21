using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHistoriqueConsultationBien : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "historique_consultation_bien",
                columns: table => new
                {
                    id_utilisateur = table.Column<int>(type: "integer", nullable: false),
                    id_bien = table.Column<int>(type: "integer", nullable: false),
                    consulte_le_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historique_consultation_bien", x => new { x.id_utilisateur, x.id_bien });
                    table.ForeignKey(
                        name: "FK_historique_consultation_bien_bien_id_bien",
                        column: x => x.id_bien,
                        principalTable: "bien",
                        principalColumn: "id_bien",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_historique_consultation_bien_utilisateur_id_utilisateur",
                        column: x => x.id_utilisateur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_historique_consultation_bien_id_bien",
                table: "historique_consultation_bien",
                column: "id_bien");

            migrationBuilder.CreateIndex(
                name: "ix_historique_consultation_recent",
                table: "historique_consultation_bien",
                columns: new[] { "id_utilisateur", "consulte_le_utc", "id_bien" },
                descending: new[] { false, true, false });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "historique_consultation_bien");
        }
    }
}
