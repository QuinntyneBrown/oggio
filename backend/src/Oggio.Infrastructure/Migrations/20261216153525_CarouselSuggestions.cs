using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CarouselSuggestions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            migrationBuilder.InsertData(
                table: "AdminDocuments",
                columns: new[] { "Id", "Data", "Version" },
                columnTypes: sql ? new[] { "nvarchar(64)", "nvarchar(max)", "uniqueidentifier" }
                    : new[] { "TEXT", "TEXT", "TEXT" },
                values: new object[] { "carousel-suggestions", "{}", Guid.Empty });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AdminDocuments",
                keyColumn: "Id",
                keyColumnType: migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer" ? "nvarchar(64)" : "TEXT",
                keyValue: "carousel-suggestions");
        }
    }
}
