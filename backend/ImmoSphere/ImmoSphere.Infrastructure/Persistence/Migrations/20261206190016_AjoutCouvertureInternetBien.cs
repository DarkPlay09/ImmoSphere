using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutCouvertureInternetBien : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bien_couverture_internet",
                columns: table => new
                {
                    id_bien = table.Column<int>(type: "integer", nullable: false),
                    operateur = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    type_reseau = table.Column<string>(type: "text", nullable: true),
                    technologie = table.Column<string>(type: "text", nullable: true),
                    descendant_min_mbps = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true),
                    descendant_max_mbps = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true),
                    montant_min_mbps = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true),
                    montant_max_mbps = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true),
                    verifie_le_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bien_couverture_internet", x => new { x.id_bien, x.operateur });
                    table.CheckConstraint("CK_bien_couverture_internet_aucun_resultat", "statut <> 'aucun_resultat' OR (\n    type_reseau IS NULL AND technologie IS NULL\n    AND descendant_min_mbps IS NULL AND descendant_max_mbps IS NULL\n    AND montant_min_mbps IS NULL AND montant_max_mbps IS NULL\n)");
                    table.CheckConstraint("CK_bien_couverture_internet_debits", "descendant_min_mbps >= 0 AND descendant_max_mbps >= 0\nAND montant_min_mbps >= 0 AND montant_max_mbps >= 0\nAND descendant_min_mbps <= descendant_max_mbps\nAND montant_min_mbps <= montant_max_mbps");
                    table.CheckConstraint("CK_bien_couverture_internet_operateur", "operateur IN ('proximus', 'voo', 'wyre')");
                    table.CheckConstraint("CK_bien_couverture_internet_statut", "statut IN ('couverture_detectee', 'aucun_resultat')");
                    table.ForeignKey(
                        name: "FK_bien_couverture_internet_bien_id_bien",
                        column: x => x.id_bien,
                        principalTable: "bien",
                        principalColumn: "id_bien",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bien_couverture_internet");
        }
    }
}
