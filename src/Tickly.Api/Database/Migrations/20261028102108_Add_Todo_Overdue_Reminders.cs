using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tickly.Api.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Todo_Overdue_Reminders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "last_overdue_reminder_on_utc",
                schema: "todos",
                table: "todo_items",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "overdue_reminder_count",
                schema: "todos",
                table: "todo_items",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "ix_todo_items_due_active",
                schema: "todos",
                table: "todo_items",
                column: "due_on_utc",
                filter: "is_completed = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_todo_items_due_active",
                schema: "todos",
                table: "todo_items");

            migrationBuilder.DropColumn(
                name: "last_overdue_reminder_on_utc",
                schema: "todos",
                table: "todo_items");

            migrationBuilder.DropColumn(
                name: "overdue_reminder_count",
                schema: "todos",
                table: "todo_items");
        }
    }
}
