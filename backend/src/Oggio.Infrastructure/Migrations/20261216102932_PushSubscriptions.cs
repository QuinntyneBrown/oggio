using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PushSubscriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            string Text(int length) => sql ? $"nvarchar({length})" : "TEXT";
            migrationBuilder.CreateTable(
                name: "PushSubscriptions",
                columns: table => new
                {
                    Id = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    SessionId = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    Endpoint = table.Column<string>(type: Text(512), maxLength: 512, nullable: false),
                    P256Dh = table.Column<string>(type: Text(87), maxLength: 87, nullable: false),
                    Auth = table.Column<string>(type: Text(22), maxLength: 22, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: sql ? "datetimeoffset" : "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PushSubscriptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PushSubscriptions_AccountSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "AccountSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PushSubscriptions_SessionId",
                table: "PushSubscriptions",
                column: "SessionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PushSubscriptions");
        }
    }
}
