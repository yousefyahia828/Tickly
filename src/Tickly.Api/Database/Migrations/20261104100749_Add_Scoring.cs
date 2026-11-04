using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tickly.Api.Database.Migrations;

/// <inheritdoc />
public partial class Add_Scoring : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "scoring");

        migrationBuilder.AddColumn<bool>(
            name: "is_scored",
            schema: "todos",
            table: "todo_items",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "score_events",
            schema: "scoring",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                todo_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                points = table.Column<int>(type: "integer", nullable: false),
                description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_score_events", x => x.id);
                table.ForeignKey(
                    name: "fk_score_events_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "auth",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "user_progress",
            schema: "scoring",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                points = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                level = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_progress", x => x.id);
                table.ForeignKey(
                    name: "fk_user_progress_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "auth",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_score_events_todo_item_id_type",
            schema: "scoring",
            table: "score_events",
            columns: new[] { "todo_item_id", "type" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_score_events_user_id_created_on_utc",
            schema: "scoring",
            table: "score_events",
            columns: new[] { "user_id", "created_on_utc" },
            descending: new[] { false, true });

        migrationBuilder.CreateIndex(
            name: "ix_user_progress_user_id",
            schema: "scoring",
            table: "user_progress",
            column: "user_id",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "score_events",
            schema: "scoring");

        migrationBuilder.DropTable(
            name: "user_progress",
            schema: "scoring");

        migrationBuilder.DropColumn(
            name: "is_scored",
            schema: "todos",
            table: "todo_items");
    }
}
