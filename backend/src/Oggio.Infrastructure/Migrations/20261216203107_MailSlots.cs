using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MailSlots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            migrationBuilder.CreateTable(
                name: "MailSlots",
                columns: table => new
                {
                    Id = table.Column<int>(type: sql ? "int" : "INTEGER", nullable: false),
                    UsedAtTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MailSlots", x => x.Id);
                });
            var slots = new object[100, 2];
            for (var i = 0; i < 100; i++)
            {
                slots[i, 0] = i + 1;
                slots[i, 1] = 0L;
            }
            migrationBuilder.InsertData("MailSlots", new[] { "Id", "UsedAtTicks" },
                sql ? new[] { "int", "bigint" } : new[] { "INTEGER", "INTEGER" }, slots);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MailSlots");
        }
    }
}
