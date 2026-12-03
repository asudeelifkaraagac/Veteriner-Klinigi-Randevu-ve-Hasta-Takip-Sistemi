using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Veteriner_Kliniği_Randevu_ve_Hasta_Takip_Sistemi.Migrations
{
    /// <inheritdoc />
    public partial class VeterinerAktif : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Aktif",
                table: "Veterinerler",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Aktif",
                table: "Veterinerler");
        }
    }
}
