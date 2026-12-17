using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EventPageDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var server = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            migrationBuilder.CreateTable(
                name: "EventDetails",
                columns: table => new
                {
                    EventId = table.Column<string>(type: server ? "nvarchar(64)" : "TEXT", maxLength: 64, nullable: false),
                    Key = table.Column<string>(type: server ? "nvarchar(40)" : "TEXT", maxLength: 40, nullable: false),
                    Value = table.Column<string>(type: server ? "nvarchar(max)" : "TEXT", nullable: false),
                    Version = table.Column<Guid>(type: server ? "uniqueidentifier" : "TEXT", nullable: false),
                    History = table.Column<string>(type: server ? "nvarchar(max)" : "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventDetails", x => new { x.EventId, x.Key });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EventDetails");
        }
    }
}
