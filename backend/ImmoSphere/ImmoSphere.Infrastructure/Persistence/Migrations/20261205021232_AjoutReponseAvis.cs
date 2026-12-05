using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutReponseAvis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "reponse_avis",
                columns: table => new
                {
                    id_reponse_avis = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_avis = table.Column<int>(type: "integer", nullable: false),
                    id_utilisateur_auteur = table.Column<int>(type: "integer", nullable: true),
                    texte = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    date_publication = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reponse_avis", x => x.id_reponse_avis);
                    table.ForeignKey(
                        name: "FK_reponse_avis_avis_id_avis",
                        column: x => x.id_avis,
                        principalTable: "avis",
                        principalColumn: "id_avis",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_reponse_avis_utilisateur_id_utilisateur_auteur",
                        column: x => x.id_utilisateur_auteur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_reponse_avis_id_avis",
                table: "reponse_avis",
                column: "id_avis",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_reponse_avis_id_utilisateur_auteur",
                table: "reponse_avis",
                column: "id_utilisateur_auteur");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reponse_avis");
        }
    }
}
