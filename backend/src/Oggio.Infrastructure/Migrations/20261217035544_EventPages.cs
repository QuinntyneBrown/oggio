using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EventPages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            var ticks = sql ? "bigint" : "INTEGER";
            string Text(int length) => sql ? $"nvarchar({length})" : "TEXT";
            migrationBuilder.CreateTable(
                name: "EventDetails",
                columns: table => new
                {
                    EventId = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    Key = table.Column<string>(type: Text(32), maxLength: 32, nullable: false),
                    Value = table.Column<string>(type: Text(4000), maxLength: 4000, nullable: false),
                    ChangedBy = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    ChangedTicks = table.Column<long>(type: ticks, nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_EventDetails", x => new { x.EventId, x.Key }));
            migrationBuilder.CreateTable(
                name: "KeptEvents",
                columns: table => new
                {
                    Id = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    Data = table.Column<string>(type: sql ? "nvarchar(max)" : "TEXT", nullable: false),
                    EndedTicks = table.Column<long>(type: ticks, nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_KeptEvents", x => x.Id));
            migrationBuilder.CreateIndex("IX_KeptEvents_EndedTicks", "KeptEvents", "EndedTicks");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "EventDetails");
            migrationBuilder.DropTable(name: "KeptEvents");
        }
    }
}
