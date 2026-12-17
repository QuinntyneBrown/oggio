using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EventEmbeddings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            var ticks = sql ? "bigint" : "INTEGER";
            var degrees = sql ? "float" : "REAL";
            string Text(int length) => sql ? $"nvarchar({length})" : "TEXT";
            // L2-318: Azure SQL compares the vectors itself. SQLite keeps the same floats as a blob.
            migrationBuilder.CreateTable(
                name: "EventEmbeddings",
                columns: table => new
                {
                    EventId = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    Model = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    TextHash = table.Column<string>(type: Text(64), maxLength: 64, nullable: false),
                    StartTicks = table.Column<long>(type: ticks, nullable: false),
                    Latitude = table.Column<double>(type: degrees, nullable: false),
                    Longitude = table.Column<double>(type: degrees, nullable: false),
                    Vector = table.Column<byte[]>(type: sql ? "vector(1536)" : "BLOB", nullable: false),
                    ChangedTicks = table.Column<long>(type: ticks, nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_EventEmbeddings", x => x.EventId));
            migrationBuilder.CreateIndex("IX_EventEmbeddings_StartTicks", "EventEmbeddings", "StartTicks");
            migrationBuilder.CreateIndex("IX_EventEmbeddings_TextHash", "EventEmbeddings", "TextHash");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "EventEmbeddings");
        }
    }
}
