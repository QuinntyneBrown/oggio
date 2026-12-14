using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations;

public partial class CalendarHealth : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<string>(
            name: "Health", table: "Feeds",
            type: migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer" ? "nvarchar(max)" : "TEXT",
            nullable: true);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "Health", table: "Feeds");
}
