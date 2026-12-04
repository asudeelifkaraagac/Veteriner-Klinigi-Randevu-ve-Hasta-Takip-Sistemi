using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Veteriner_Kliniği_Randevu_ve_Hasta_Takip_Sistemi.Migrations
{
    /// <inheritdoc />
    public partial class ModelGuncellemesi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<bool>(
                name: "Aktif",
                table: "Veterinerler",
                type: "boolean",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "boolean");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<bool>(
                name: "Aktif",
                table: "Veterinerler",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: true);
        }
    }
}
