using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tickly.Api.Database.Migrations
{
    /// <inheritdoc />
    public partial class Add_RefreshToken_Session_Info : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "device_name",
                schema: "identity",
                table: "refresh_tokens",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ip_address",
                schema: "identity",
                table: "refresh_tokens",
                type: "character varying(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "last_used_on_utc",
                schema: "identity",
                table: "refresh_tokens",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "device_name",
                schema: "identity",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "ip_address",
                schema: "identity",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "last_used_on_utc",
                schema: "identity",
                table: "refresh_tokens");
        }
    }
}
