using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tickly.Api.Database.Migrations;

/// <inheritdoc />
public partial class Add_Quartz_Schema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql($"CREATE SCHEMA IF NOT EXISTS {Schemas.Quartz}");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql($"DROP SCHEMA IF EXISTS {Schemas.Quartz}");
    }
}
