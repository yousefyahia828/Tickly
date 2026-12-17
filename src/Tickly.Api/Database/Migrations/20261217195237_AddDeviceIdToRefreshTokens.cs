using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tickly.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddDeviceIdToRefreshTokens : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_refresh_tokens_user_id",
            schema: "identity",
            table: "refresh_tokens");

        migrationBuilder.DropColumn(
            name: "ip_address",
            schema: "identity",
            table: "refresh_tokens");

        migrationBuilder.AddColumn<Guid>(
            name: "device_id",
            schema: "identity",
            table: "refresh_tokens",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_refresh_tokens_user_id_device_id",
            schema: "identity",
            table: "refresh_tokens",
            columns: new[] { "user_id", "device_id" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_refresh_tokens_user_id_device_id",
            schema: "identity",
            table: "refresh_tokens");

        migrationBuilder.DropColumn(
            name: "device_id",
            schema: "identity",
            table: "refresh_tokens");

        migrationBuilder.AddColumn<string>(
            name: "ip_address",
            schema: "identity",
            table: "refresh_tokens",
            type: "character varying(45)",
            maxLength: 45,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_refresh_tokens_user_id",
            schema: "identity",
            table: "refresh_tokens",
            column: "user_id");
    }
}
