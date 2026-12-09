using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFaqTraductions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "faq_traduction",
                columns: table => new
                {
                    id_faq = table.Column<int>(type: "integer", nullable: false),
                    code_langue = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    titre = table.Column<string>(type: "text", nullable: false),
                    libelle = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_faq_traduction", x => new { x.id_faq, x.code_langue });
                    table.ForeignKey(
                        name: "FK_faq_traduction_faq_id_faq",
                        column: x => x.id_faq,
                        principalTable: "faq",
                        principalColumn: "id_faq",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "faq_traduction");
        }
    }
}
