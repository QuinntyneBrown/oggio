using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Accounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            var guid = sql ? "uniqueidentifier" : "TEXT";
            var time = sql ? "datetimeoffset" : "TEXT";
            var flag = sql ? "bit" : "INTEGER";
            var number = sql ? "bigint" : "INTEGER";
            string Text(int length) => sql ? $"nvarchar({length})" : "TEXT";
            migrationBuilder.CreateTable(
                name: "Accounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: guid, nullable: false),
                    Subject = table.Column<string>(type: Text(255), maxLength: 255, nullable: false),
                    Email = table.Column<string>(type: Text(320), maxLength: 320, nullable: false),
                    Name = table.Column<string>(type: Text(200), maxLength: 200, nullable: false),
                    PictureUrl = table.Column<string>(type: Text(512), maxLength: 512, nullable: true),
                    HouseholdId = table.Column<string>(type: Text(64), maxLength: 64, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: time, nullable: false),
                    LastSignInAt = table.Column<DateTimeOffset>(type: time, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AccountSessions",
                columns: table => new
                {
                    Id = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    AccountId = table.Column<Guid>(type: guid, nullable: false),
                    Device = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    City = table.Column<string>(type: Text(100), maxLength: 100, nullable: true),
                    SignedInAt = table.Column<DateTimeOffset>(type: time, nullable: false),
                    LastActiveAt = table.Column<DateTimeOffset>(type: time, nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: time, nullable: true),
                    EndReason = table.Column<string>(type: Text(32), maxLength: 32, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuthAttempts",
                columns: table => new
                {
                    Id = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    Browser = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    Nonce = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    Verifier = table.Column<string>(type: Text(128), maxLength: 128, nullable: false),
                    SignUp = table.Column<bool>(type: flag, nullable: false),
                    ReturnTo = table.Column<string>(type: Text(256), maxLength: 256, nullable: true),
                    Expires = table.Column<long>(type: number, nullable: false),
                    Used = table.Column<bool>(type: flag, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthAttempts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HouseholdKeys",
                columns: table => new
                {
                    Id = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    HouseholdId = table.Column<string>(type: Text(64), maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HouseholdKeys", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PendingIdentities",
                columns: table => new
                {
                    Id = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    Subject = table.Column<string>(type: Text(255), maxLength: 255, nullable: false),
                    Email = table.Column<string>(type: Text(320), maxLength: 320, nullable: false),
                    Name = table.Column<string>(type: Text(200), maxLength: 200, nullable: false),
                    PictureUrl = table.Column<string>(type: Text(512), maxLength: 512, nullable: true),
                    ReturnTo = table.Column<string>(type: Text(256), maxLength: 256, nullable: true),
                    Expires = table.Column<long>(type: number, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PendingIdentities", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_HouseholdId",
                table: "Accounts",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_Subject",
                table: "Accounts",
                column: "Subject",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountSessions_AccountId",
                table: "AccountSessions",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_HouseholdKeys_HouseholdId",
                table: "HouseholdKeys",
                column: "HouseholdId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Accounts");

            migrationBuilder.DropTable(
                name: "AccountSessions");

            migrationBuilder.DropTable(
                name: "AuthAttempts");

            migrationBuilder.DropTable(
                name: "HouseholdKeys");

            migrationBuilder.DropTable(
                name: "PendingIdentities");
        }
    }
}
