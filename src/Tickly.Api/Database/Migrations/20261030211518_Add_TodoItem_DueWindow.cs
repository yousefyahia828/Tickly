using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tickly.Api.Database.Migrations;

/// <inheritdoc />
public partial class Add_TodoItem_DueWindow : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<TimeSpan>(
            name: "due_window",
            schema: "todos",
            table: "todo_items",
            type: "interval",
            nullable: false,
            defaultValue: new TimeSpan(0, 0, 0, 0, 0));
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "due_window",
            schema: "todos",
            table: "todo_items");
    }
}
