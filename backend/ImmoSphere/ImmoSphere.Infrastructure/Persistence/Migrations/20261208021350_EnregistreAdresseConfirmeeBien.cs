using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnregistreAdresseConfirmeeBien : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "adresse_latitude",
                table: "bien",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "adresse_longitude",
                table: "bien",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "identifiant_adresse_best",
                table: "bien",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "adresse_latitude",
                table: "bien");

            migrationBuilder.DropColumn(
                name: "adresse_longitude",
                table: "bien");

            migrationBuilder.DropColumn(
                name: "identifiant_adresse_best",
                table: "bien");
        }
    }
}
