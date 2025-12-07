using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoDocGenerator.Migrations
{
    /// <inheritdoc />
    public partial class AddErDiagramToSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ErDiagram",
                table: "Snapshots",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ErDiagram",
                table: "Snapshots");
        }
    }
}
