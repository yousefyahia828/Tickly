using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tickly.Api.Database.Migrations;

/// <inheritdoc />
public partial class Add_Score_Event_HiddenOnUtc : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "hidden_on_utc",
            schema: "scoring",
            table: "score_events",
            type: "timestamp with time zone",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "hidden_on_utc",
            schema: "scoring",
            table: "score_events");
    }
}
