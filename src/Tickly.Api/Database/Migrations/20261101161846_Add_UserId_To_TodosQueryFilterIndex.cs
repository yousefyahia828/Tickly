using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tickly.Api.Database.Migrations;

/// <inheritdoc />
public partial class Add_UserId_To_TodosQueryFilterIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_todo_items_due_active",
            schema: "todos",
            table: "todo_items");

        migrationBuilder.DropIndex(
            name: "ix_todo_items_user_id",
            schema: "todos",
            table: "todo_items");

        migrationBuilder.CreateIndex(
            name: "ix_todo_items_due_active",
            schema: "todos",
            table: "todo_items",
            columns: new[] { "user_id", "due_on_utc" },
            filter: "is_completed = false");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_todo_items_due_active",
            schema: "todos",
            table: "todo_items");

        migrationBuilder.CreateIndex(
            name: "ix_todo_items_due_active",
            schema: "todos",
            table: "todo_items",
            column: "due_on_utc",
            filter: "is_completed = false");

        migrationBuilder.CreateIndex(
            name: "ix_todo_items_user_id",
            schema: "todos",
            table: "todo_items",
            column: "user_id");
    }
}
