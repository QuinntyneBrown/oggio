using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CalendarRevision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CheckedAt",
                table: "Feeds",
                type: migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer" ? "datetimeoffset" : "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CheckedAt",
                table: "Feeds");
        }
    }
}
