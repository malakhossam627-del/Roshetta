using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rosetta.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddPasswordHashToAppUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PasswordHash",
                table: "APP_USER",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PasswordHash",
                table: "APP_USER");
        }
    }
}
