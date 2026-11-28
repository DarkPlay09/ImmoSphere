using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceVue360ColumnWithTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "vue_360",
                table: "bien");

            migrationBuilder.CreateTable(
                name: "vue_360",
                columns: table => new
                {
                    id_vue_360 = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    libelle = table.Column<string>(type: "text", nullable: false),
                    chemin = table.Column<string>(type: "text", nullable: false),
                    ordre = table.Column<int>(type: "integer", nullable: false),
                    texte_alternatif = table.Column<string>(type: "text", nullable: false),
                    surface = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    id_bien = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vue_360", x => x.id_vue_360);
                    table.ForeignKey(
                        name: "FK_vue_360_bien_id_bien",
                        column: x => x.id_bien,
                        principalTable: "bien",
                        principalColumn: "id_bien",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_vue_360_id_bien_ordre",
                table: "vue_360",
                columns: new[] { "id_bien", "ordre" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "vue_360");

            migrationBuilder.AddColumn<string>(
                name: "vue_360",
                table: "bien",
                type: "text",
                nullable: true);
        }
    }
}
