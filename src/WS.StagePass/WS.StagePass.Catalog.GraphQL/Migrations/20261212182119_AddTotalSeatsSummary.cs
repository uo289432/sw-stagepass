using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WS.StagePass.Catalog.Migrations
{
    /// <inheritdoc />
    public partial class AddTotalSeatsSummary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TotalSeatsSummary",
                table: "Concerts",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TotalSeatsSummary",
                table: "Concerts");
        }
    }
}
