using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    public partial class AddNotaryAddressAndDescription : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "rue",
                table: "notaire",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "numero",
                table: "notaire",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "boite",
                table: "notaire",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "code_postal",
                table: "notaire",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "localite",
                table: "notaire",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "notaire",
                type: "text",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "description",
                table: "notaire");

            migrationBuilder.DropColumn(
                name: "localite",
                table: "notaire");

            migrationBuilder.DropColumn(
                name: "code_postal",
                table: "notaire");

            migrationBuilder.DropColumn(
                name: "boite",
                table: "notaire");

            migrationBuilder.DropColumn(
                name: "numero",
                table: "notaire");

            migrationBuilder.DropColumn(
                name: "rue",
                table: "notaire");
        }
    }
}
