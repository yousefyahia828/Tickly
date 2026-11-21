using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace Tickly.Api.Database.Migrations;

/// <inheritdoc />
public partial class Create_Database : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "auth");

        migrationBuilder.EnsureSchema(
            name: "notifications");

        migrationBuilder.EnsureSchema(
            name: "messaging");

        migrationBuilder.EnsureSchema(
            name: "scoring");

        migrationBuilder.EnsureSchema(
            name: "todos");

        migrationBuilder.CreateTable(
            name: "outbox_messages",
            schema: "messaging",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "text", nullable: false),
                content = table.Column<string>(type: "text", nullable: false),
                created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                processed_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                retry_count = table.Column<int>(type: "integer", nullable: false),
                error = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_outbox_messages", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "users",
            schema: "auth",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                first_name = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                last_name = table.Column<string>(type: "text", nullable: false),
                email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                password_hash = table.Column<string>(type: "text", nullable: false),
                email_verified = table.Column<bool>(type: "boolean", nullable: false),
                pending_email = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_users", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "email_verification_tokens",
            schema: "auth",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "text", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                expires_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_email_verification_tokens", x => x.id);
                table.ForeignKey(
                    name: "fk_email_verification_tokens_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "auth",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "notifications",
            schema: "notifications",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                body = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                subject_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                subject_id = table.Column<Guid>(type: "uuid", nullable: true),
                deduplication_key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                read_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_notifications", x => x.id);
                table.ForeignKey(
                    name: "fk_notifications_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "auth",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "password_reset_tokens",
            schema: "auth",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                expires_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_password_reset_tokens", x => x.id);
                table.ForeignKey(
                    name: "fk_password_reset_tokens_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "auth",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "refresh_tokens",
            schema: "auth",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                token = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                expires_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_refresh_tokens", x => x.id);
                table.ForeignKey(
                    name: "fk_refresh_tokens_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "auth",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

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
            name: "todo_items",
            schema: "todos",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                priority = table.Column<string>(type: "text", nullable: false),
                is_completed = table.Column<bool>(type: "boolean", nullable: false),
                created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                due_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                completed_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                due_window = table.Column<TimeSpan>(type: "interval", nullable: false),
                is_scored = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                reminder_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                reminder_sent_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                last_overdue_reminder_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                overdue_reminder_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                search_vector = table.Column<NpgsqlTsVector>(type: "tsvector", nullable: true, computedColumnSql: "setweight(to_tsvector('simple', coalesce(\"title\", '')), 'A') ||\r\nsetweight(to_tsvector('simple', coalesce(\"description\", '')), 'B')", stored: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_todo_items", x => x.id);
                table.ForeignKey(
                    name: "fk_todo_items_users_user_id",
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
            name: "ix_email_verification_tokens_expires_on_utc",
            schema: "auth",
            table: "email_verification_tokens",
            column: "expires_on_utc");

        migrationBuilder.CreateIndex(
            name: "ix_email_verification_tokens_user_id",
            schema: "auth",
            table: "email_verification_tokens",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_notifications_id_user_id",
            schema: "notifications",
            table: "notifications",
            columns: new[] { "id", "user_id" },
            descending: new[] { false, true },
            filter: "\"read_on_utc\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_notifications_user_id_deduplication_key",
            schema: "notifications",
            table: "notifications",
            columns: new[] { "user_id", "deduplication_key" },
            unique: true,
            filter: "\"deduplication_key\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "ix_notificatons_unread_count_user_id_read_on_utc",
            schema: "notifications",
            table: "notifications",
            columns: new[] { "user_id", "read_on_utc" },
            filter: "\"read_on_utc\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "ix_outbox_messages_processed_on_utc_retry_count",
            schema: "messaging",
            table: "outbox_messages",
            columns: new[] { "processed_on_utc", "retry_count" })
            .Annotation("Npgsql:IndexInclude", new[] { "created_on_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_password_reset_tokens_expires_on_utc",
            schema: "auth",
            table: "password_reset_tokens",
            column: "expires_on_utc");

        migrationBuilder.CreateIndex(
            name: "ix_password_reset_tokens_user_id",
            schema: "auth",
            table: "password_reset_tokens",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_refresh_tokens_expires_on_utc",
            schema: "auth",
            table: "refresh_tokens",
            column: "expires_on_utc");

        migrationBuilder.CreateIndex(
            name: "ix_refresh_tokens_token",
            schema: "auth",
            table: "refresh_tokens",
            column: "token",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_refresh_tokens_user_id",
            schema: "auth",
            table: "refresh_tokens",
            column: "user_id");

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
            name: "ix_todo_items_due_active",
            schema: "todos",
            table: "todo_items",
            columns: new[] { "user_id", "due_on_utc" },
            filter: "is_completed = false");

        migrationBuilder.CreateIndex(
            name: "ix_todo_items_search_vector",
            schema: "todos",
            table: "todo_items",
            column: "search_vector")
            .Annotation("Npgsql:IndexMethod", "GIN");

        migrationBuilder.CreateIndex(
            name: "ix_user_progress_user_id",
            schema: "scoring",
            table: "user_progress",
            column: "user_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_users_email",
            schema: "auth",
            table: "users",
            column: "email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "email_verification_tokens",
            schema: "auth");

        migrationBuilder.DropTable(
            name: "notifications",
            schema: "notifications");

        migrationBuilder.DropTable(
            name: "outbox_messages",
            schema: "messaging");

        migrationBuilder.DropTable(
            name: "password_reset_tokens",
            schema: "auth");

        migrationBuilder.DropTable(
            name: "refresh_tokens",
            schema: "auth");

        migrationBuilder.DropTable(
            name: "score_events",
            schema: "scoring");

        migrationBuilder.DropTable(
            name: "todo_items",
            schema: "todos");

        migrationBuilder.DropTable(
            name: "user_progress",
            schema: "scoring");

        migrationBuilder.DropTable(
            name: "users",
            schema: "auth");
    }
}
