using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutInformationsGestionAgence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "annee_fondation",
                table: "agence",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "forme_juridique",
                table: "agence",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "horaires",
                table: "agence",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "langues",
                table: "agence",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<string>(
                name: "numero_ipi",
                table: "agence",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "perimetres",
                table: "agence",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<string>(
                name: "region",
                table: "agence",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "services",
                table: "agence",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<List<string>>(
                name: "typologies",
                table: "agence",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "annee_fondation",
                table: "agence");

            migrationBuilder.DropColumn(
                name: "forme_juridique",
                table: "agence");

            migrationBuilder.DropColumn(
                name: "horaires",
                table: "agence");

            migrationBuilder.DropColumn(
                name: "langues",
                table: "agence");

            migrationBuilder.DropColumn(
                name: "numero_ipi",
                table: "agence");

            migrationBuilder.DropColumn(
                name: "perimetres",
                table: "agence");

            migrationBuilder.DropColumn(
                name: "region",
                table: "agence");

            migrationBuilder.DropColumn(
                name: "services",
                table: "agence");

            migrationBuilder.DropColumn(
                name: "typologies",
                table: "agence");
        }
    }
}
