using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Shares : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            migrationBuilder.CreateTable(
                name: "ShareContacts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    AccountId = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    Member = table.Column<string>(type: sql ? "nvarchar(16)" : "TEXT", maxLength: 16, nullable: true),
                    Name = table.Column<string>(type: sql ? "nvarchar(60)" : "TEXT", maxLength: 60, nullable: true),
                    Email = table.Column<string>(type: sql ? "nvarchar(254)" : "TEXT", maxLength: 254, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShareContacts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShareContacts_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Shares",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    AccountId = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    Key = table.Column<string>(type: sql ? "nvarchar(64)" : "TEXT", maxLength: 64, nullable: false),
                    Position = table.Column<int>(type: sql ? "int" : "INTEGER", nullable: false),
                    Kind = table.Column<string>(type: sql ? "nvarchar(8)" : "TEXT", maxLength: 8, nullable: false),
                    EventId = table.Column<string>(type: sql ? "nvarchar(64)" : "TEXT", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: sql ? "nvarchar(60)" : "TEXT", maxLength: 60, nullable: true),
                    Email = table.Column<string>(type: sql ? "nvarchar(254)" : "TEXT", maxLength: 254, nullable: true),
                    Note = table.Column<string>(type: sql ? "nvarchar(500)" : "TEXT", maxLength: 500, nullable: true),
                    State = table.Column<string>(type: sql ? "nvarchar(8)" : "TEXT", maxLength: 8, nullable: false),
                    Attempts = table.Column<int>(type: sql ? "int" : "INTEGER", nullable: false),
                    CreatedTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: false),
                    NextAttemptTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: true),
                    EndedTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Shares", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Shares_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ShareStops",
                columns: table => new
                {
                    AddressHash = table.Column<string>(type: sql ? "nvarchar(64)" : "TEXT", maxLength: 64, nullable: false),
                    AccountId = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    StoppedAt = table.Column<DateTimeOffset>(type: sql ? "datetimeoffset" : "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShareStops", x => new { x.AddressHash, x.AccountId });
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShareContacts_AccountId_Member",
                table: "ShareContacts",
                columns: new[] { "AccountId", "Member" },
                unique: true,
                // SQL Server counts two empty members as a duplicate. SQLite does not.
                filter: sql ? "[Member] IS NOT NULL" : null);

            migrationBuilder.CreateIndex(
                name: "IX_Shares_AccountId_Key_Position",
                table: "Shares",
                columns: new[] { "AccountId", "Key", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Shares_State_NextAttemptTicks",
                table: "Shares",
                columns: new[] { "State", "NextAttemptTicks" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShareContacts");

            migrationBuilder.DropTable(
                name: "Shares");

            migrationBuilder.DropTable(
                name: "ShareStops");
        }
    }
}
