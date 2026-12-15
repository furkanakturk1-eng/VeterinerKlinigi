using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Petsis.Data.Migrations
{
    /// <inheritdoc />
    public partial class McpAnahtari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "McpAnahtarOzeti",
                table: "AspNetUsers",
                type: "TEXT",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "McpAnahtarOzeti",
                table: "AspNetUsers");
        }
    }
}
