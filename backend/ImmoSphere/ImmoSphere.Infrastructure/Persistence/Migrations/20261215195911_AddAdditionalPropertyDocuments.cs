using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAdditionalPropertyDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "document_additionnel_bien",
                columns: table => new
                {
                    id_document = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_bien = table.Column<int>(type: "integer", nullable: false),
                    nom = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    chemin = table.Column<string>(type: "text", nullable: false),
                    type_mime = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    taille_octets = table.Column<long>(type: "bigint", nullable: false),
                    ordre = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_additionnel_bien", x => x.id_document);
                    table.ForeignKey(
                        name: "FK_document_additionnel_bien_bien_id_bien",
                        column: x => x.id_bien,
                        principalTable: "bien",
                        principalColumn: "id_bien",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_document_additionnel_bien_id_bien_ordre",
                table: "document_additionnel_bien",
                columns: new[] { "id_bien", "ordre" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "document_additionnel_bien");
        }
    }
}
