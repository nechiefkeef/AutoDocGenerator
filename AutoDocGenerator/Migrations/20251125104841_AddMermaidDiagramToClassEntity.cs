using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoDocGenerator.Migrations
{
    /// <inheritdoc />
    public partial class AddMermaidDiagramToClassEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MermaidDiagram",
                table: "Classes",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MermaidDiagram",
                table: "Classes");
        }
    }
}
