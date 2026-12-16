using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PushSends : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            string Text(int length) => sql ? $"nvarchar({length})" : "TEXT";
            migrationBuilder.CreateTable(
                name: "PushSends",
                columns: table => new
                {
                    AccountId = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    LocalDate = table.Column<string>(type: Text(10), maxLength: 10, nullable: false),
                    PickKey = table.Column<string>(type: Text(512), maxLength: 512, nullable: false),
                    Count = table.Column<int>(type: sql ? "int" : "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PushSends", x => new { x.AccountId, x.LocalDate });
                    table.ForeignKey(
                        name: "FK_PushSends_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PushSends");
        }
    }
}
