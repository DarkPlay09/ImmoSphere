using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    public partial class AjoutDemandesAssociationNotaire : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "demande_association_notaire",
                columns: table => new
                {
                    id_demande = table.Column<Guid>(type: "uuid", nullable: false),
                    id_utilisateur = table.Column<int>(type: "integer", nullable: false),
                    id_notaire = table.Column<int>(type: "integer", nullable: false),
                    id_bien = table.Column<int>(type: "integer", nullable: false),
                    message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    date_envoi_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_demande_association_notaire", x => x.id_demande);
                    table.ForeignKey(
                        name: "FK_demande_association_notaire_bien_id_bien",
                        column: x => x.id_bien,
                        principalTable: "bien",
                        principalColumn: "id_bien",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_demande_association_notaire_notaire_id_notaire",
                        column: x => x.id_notaire,
                        principalTable: "notaire",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_demande_association_notaire_utilisateur_id_utilisateur",
                        column: x => x.id_utilisateur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_demande_association_notaire_id_bien",
                table: "demande_association_notaire",
                column: "id_bien");

            migrationBuilder.CreateIndex(
                name: "IX_demande_association_notaire_id_notaire",
                table: "demande_association_notaire",
                column: "id_notaire");

            migrationBuilder.CreateIndex(
                name: "UX_demande_association_notaire_pending",
                table: "demande_association_notaire",
                columns: new[] { "id_utilisateur", "id_bien" },
                unique: true,
                filter: "statut = 'pending'");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "demande_association_notaire");
        }
    }
}
