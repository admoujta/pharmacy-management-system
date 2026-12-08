using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pharmacy_management_system.Migrations
{
    /// <inheritdoc />
    public partial class HardenUserSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DoitChangerMotDePasse",
                table: "Utilisateurs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SecurityStamp",
                table: "Utilisateurs",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DoitChangerMotDePasse",
                table: "Utilisateurs");

            migrationBuilder.DropColumn(
                name: "SecurityStamp",
                table: "Utilisateurs");
        }
    }
}
