using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tickly.Api.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Pomodoro_Sessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "pomodoro");

            migrationBuilder.CreateTable(
                name: "pomodoro_sessions",
                schema: "pomodoro",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    todo_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    started_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    focus_duration = table.Column<TimeSpan>(type: "interval", nullable: false),
                    break_duration = table.Column<TimeSpan>(type: "interval", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ended_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    break_ends_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pomodoro_sessions", x => x.id);
                    table.ForeignKey(
                        name: "fk_pomodoro_sessions_todo_items_todo_item_id",
                        column: x => x.todo_item_id,
                        principalSchema: "todos",
                        principalTable: "todo_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_pomodoro_sessions_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "auth",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pomodoro_sessions_running_started",
                schema: "pomodoro",
                table: "pomodoro_sessions",
                column: "started_on_utc",
                filter: "status = 'Running'");

            migrationBuilder.CreateIndex(
                name: "ix_pomodoro_sessions_todo_item_id",
                schema: "pomodoro",
                table: "pomodoro_sessions",
                column: "todo_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_pomodoro_sessions_user_id_break_ends_on_utc",
                schema: "pomodoro",
                table: "pomodoro_sessions",
                columns: new[] { "user_id", "break_ends_on_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_pomodoro_sessions_user_id_started_on_utc",
                schema: "pomodoro",
                table: "pomodoro_sessions",
                columns: new[] { "user_id", "started_on_utc" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_pomodoro_sessions_user_running",
                schema: "pomodoro",
                table: "pomodoro_sessions",
                column: "user_id",
                unique: true,
                filter: "status = 'Running'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pomodoro_sessions",
                schema: "pomodoro");
        }
    }
}
