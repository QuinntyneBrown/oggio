using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CollectionUpdates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            migrationBuilder.CreateTable(
                name: "CollectionMailings",
                columns: table => new
                {
                    CollectionId = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    Date = table.Column<DateOnly>(type: sql ? "date" : "TEXT", nullable: false),
                    PlannedTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: false),
                    Emails = table.Column<int>(type: sql ? "int" : "INTEGER", nullable: false),
                    Headline = table.Column<string>(type: sql ? "nvarchar(80)" : "TEXT", maxLength: 80, nullable: false),
                    Intro = table.Column<string>(type: sql ? "nvarchar(300)" : "TEXT", maxLength: 300, nullable: false),
                    WordsTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollectionMailings", x => new { x.CollectionId, x.Date });
                });

            migrationBuilder.CreateTable(
                name: "CollectionMembers",
                columns: table => new
                {
                    CollectionId = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    EventId = table.Column<string>(type: sql ? "nvarchar(64)" : "TEXT", maxLength: 64, nullable: false),
                    JoinedTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: false),
                    EndsTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollectionMembers", x => new { x.CollectionId, x.EventId });
                });

            migrationBuilder.CreateIndex(
                name: "IX_CollectionMembers_EndsTicks",
                table: "CollectionMembers",
                column: "EndsTicks");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CollectionMailings");

            migrationBuilder.DropTable(
                name: "CollectionMembers");
        }
    }
}
