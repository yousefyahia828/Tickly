using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tickly.Api.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_Unread_Notifications_Index : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_notificatons_unread_count_user_id_read_on_utc",
                schema: "notifications",
                table: "notifications",
                columns: new[] { "user_id", "read_on_utc" },
                filter: "\"read_on_utc\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_notificatons_unread_count_user_id_read_on_utc",
                schema: "notifications",
                table: "notifications");
        }
    }
}
