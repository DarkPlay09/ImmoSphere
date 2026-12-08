using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SuppressionDemarchesAchat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "demarche_achat");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "demarche_achat",
                columns: table => new
                {
                    id_utilisateur = table.Column<int>(type: "integer", nullable: false),
                    id_bien = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_demarche_achat", x => new { x.id_utilisateur, x.id_bien });
                    table.ForeignKey(
                        name: "FK_demarche_achat_bien_id_bien",
                        column: x => x.id_bien,
                        principalTable: "bien",
                        principalColumn: "id_bien",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_demarche_achat_utilisateur_id_utilisateur",
                        column: x => x.id_utilisateur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_demarche_achat_id_bien",
                table: "demarche_achat",
                column: "id_bien");
        }
    }
}
