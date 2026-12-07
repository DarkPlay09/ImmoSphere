using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutSignalementAvis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "signalement_avis",
                columns: table => new
                {
                    id_signalement_avis = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_avis = table.Column<int>(type: "integer", nullable: false),
                    id_utilisateur_auteur = table.Column<int>(type: "integer", nullable: false),
                    motif = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    commentaire = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    date_signalement = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    statut = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "EN_ATTENTE")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_signalement_avis", x => x.id_signalement_avis);
                    table.ForeignKey(
                        name: "FK_signalement_avis_avis_id_avis",
                        column: x => x.id_avis,
                        principalTable: "avis",
                        principalColumn: "id_avis",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_signalement_avis_utilisateur_id_utilisateur_auteur",
                        column: x => x.id_utilisateur_auteur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_signalement_avis_id_avis_id_utilisateur_auteur",
                table: "signalement_avis",
                columns: new[] { "id_avis", "id_utilisateur_auteur" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_signalement_avis_id_utilisateur_auteur",
                table: "signalement_avis",
                column: "id_utilisateur_auteur");

            migrationBuilder.CreateIndex(
                name: "IX_signalement_avis_statut_date_signalement",
                table: "signalement_avis",
                columns: new[] { "statut", "date_signalement" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "signalement_avis");
        }
    }
}
