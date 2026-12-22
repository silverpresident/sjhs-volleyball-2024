using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VolleyballRallyManager.Lib.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RulesMarkdown",
                table: "Tournaments",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RulesMarkdown",
                table: "Tournaments");
        }
    }
}
