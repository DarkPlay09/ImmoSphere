using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRetouchePhotoIa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "retouche_photo_ia",
                columns: table => new
                {
                    id_retouche_photo_ia = table.Column<Guid>(type: "uuid", nullable: false),
                    id_photo_source = table.Column<int>(type: "integer", nullable: true),
                    id_photo_acceptee = table.Column<int>(type: "integer", nullable: true),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    cloudinary_tache_id = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    cloudinary_asset_source_id = table.Column<string>(type: "text", nullable: true),
                    cree_le_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    apercu_expire_le_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_retouche_photo_ia", x => x.id_retouche_photo_ia);
                    table.ForeignKey(
                        name: "FK_retouche_photo_ia_image_id_photo_acceptee",
                        column: x => x.id_photo_acceptee,
                        principalTable: "image",
                        principalColumn: "id_image",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_retouche_photo_ia_image_id_photo_source",
                        column: x => x.id_photo_source,
                        principalTable: "image",
                        principalColumn: "id_image",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_retouche_photo_ia_cloudinary_tache_id",
                table: "retouche_photo_ia",
                column: "cloudinary_tache_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_retouche_photo_ia_id_photo_acceptee",
                table: "retouche_photo_ia",
                column: "id_photo_acceptee",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_retouche_photo_ia_id_photo_source",
                table: "retouche_photo_ia",
                column: "id_photo_source");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "retouche_photo_ia");
        }
    }
}
