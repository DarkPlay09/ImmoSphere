using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    public partial class AddNotaries : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "notaire",
                columns: table => new
                {
                    id_utilisateur = table.Column<int>(type: "integer", nullable: false),
                    id_province = table.Column<int>(type: "integer", nullable: false),
                    est_verifie = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notaire", x => x.id_utilisateur);
                    table.ForeignKey(
                        name: "FK_notaire_province_id_province",
                        column: x => x.id_province,
                        principalTable: "province",
                        principalColumn: "id_province",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_notaire_utilisateur_id_utilisateur",
                        column: x => x.id_utilisateur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "notaire_langue",
                columns: table => new
                {
                    id_utilisateur = table.Column<int>(type: "integer", nullable: false),
                    code_langue = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notaire_langue", x => new { x.id_utilisateur, x.code_langue });
                    table.ForeignKey(
                        name: "FK_notaire_langue_notaire_id_utilisateur",
                        column: x => x.id_utilisateur,
                        principalTable: "notaire",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_notaire_id_province",
                table: "notaire",
                column: "id_province");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "notaire_langue");
            migrationBuilder.DropTable(name: "notaire");
        }
    }
}
