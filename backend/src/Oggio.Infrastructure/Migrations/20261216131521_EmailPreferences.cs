using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EmailPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            var flag = sql ? "bit" : "INTEGER";
            var moment = sql ? "datetimeoffset" : "TEXT";
            migrationBuilder.AddColumn<bool>(
                name: "EmailPick",
                table: "Accounts",
                type: flag,
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EmailPickConsentAt",
                table: "Accounts",
                type: moment,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailTime",
                table: "Accounts",
                type: sql ? "nvarchar(5)" : "TEXT",
                maxLength: 5,
                nullable: false,
                defaultValue: "07:00");

            migrationBuilder.AddColumn<bool>(
                name: "WeeklyLookAhead",
                table: "Accounts",
                type: flag,
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "WeeklyLookAheadConsentAt",
                table: "Accounts",
                type: moment,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailPick",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "EmailPickConsentAt",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "EmailTime",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "WeeklyLookAhead",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "WeeklyLookAheadConsentAt",
                table: "Accounts");
        }
    }
}
