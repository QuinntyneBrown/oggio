using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Exports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            migrationBuilder.CreateTable(
                name: "Exports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    AccountId = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    Status = table.Column<string>(type: sql ? "nvarchar(8)" : "TEXT", maxLength: 8, nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: sql ? "datetimeoffset" : "TEXT", nullable: false),
                    Attempts = table.Column<int>(type: sql ? "int" : "INTEGER", nullable: false),
                    NextAttemptAt = table.Column<DateTimeOffset>(type: sql ? "datetimeoffset" : "TEXT", nullable: true),
                    ReadyAt = table.Column<DateTimeOffset>(type: sql ? "datetimeoffset" : "TEXT", nullable: true),
                    EndedAt = table.Column<DateTimeOffset>(type: sql ? "datetimeoffset" : "TEXT", nullable: true),
                    TokenHash = table.Column<string>(type: sql ? "nvarchar(64)" : "TEXT", maxLength: 64, nullable: true),
                    File = table.Column<byte[]>(type: sql ? "varbinary(max)" : "BLOB", nullable: true),
                    FileName = table.Column<string>(type: sql ? "nvarchar(40)" : "TEXT", maxLength: 40, nullable: true),
                    Size = table.Column<int>(type: sql ? "int" : "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Exports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Exports_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Exports_AccountId",
                table: "Exports",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Exports_TokenHash",
                table: "Exports",
                column: "TokenHash");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Exports");
        }
    }
}
