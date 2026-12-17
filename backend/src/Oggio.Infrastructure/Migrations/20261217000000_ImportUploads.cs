using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ImportUploads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            var number = sql ? "int" : "INTEGER";
            var guid = sql ? "uniqueidentifier" : "TEXT";
            string Text(int length) => sql ? $"nvarchar({length})" : "TEXT";
            migrationBuilder.CreateTable(
                name: "ImportRuns",
                columns: table => new
                {
                    Id = table.Column<string>(type: Text(32), maxLength: 32, nullable: false),
                    Actor = table.Column<string>(type: Text(32), maxLength: 32, nullable: false),
                    RequestId = table.Column<Guid>(type: guid, nullable: false),
                    FileName = table.Column<string>(type: Text(255), maxLength: 255, nullable: false),
                    Destination = table.Column<string>(type: Text(8), maxLength: 8, nullable: false),
                    Length = table.Column<int>(type: number, nullable: false),
                    Received = table.Column<int>(type: number, nullable: false),
                    Status = table.Column<string>(type: Text(16), maxLength: 16, nullable: false),
                    Rows = table.Column<int>(type: number, nullable: true),
                    Error = table.Column<string>(type: Text(500), maxLength: 500, nullable: true),
                    CreatedTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: false),
                    Version = table.Column<Guid>(type: guid, nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_ImportRuns", x => x.Id));
            migrationBuilder.CreateIndex("IX_ImportRuns_Actor_RequestId", "ImportRuns", new[] { "Actor", "RequestId" },
                unique: true);
            migrationBuilder.CreateTable(
                name: "ImportParts",
                columns: table => new
                {
                    RunId = table.Column<string>(type: Text(32), maxLength: 32, nullable: false),
                    Start = table.Column<int>(type: number, nullable: false),
                    Bytes = table.Column<byte[]>(type: sql ? "varbinary(max)" : "BLOB", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportParts", x => new { x.RunId, x.Start });
                    table.ForeignKey("FK_ImportParts_ImportRuns_RunId", x => x.RunId, "ImportRuns", "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ImportParts");
            migrationBuilder.DropTable(name: "ImportRuns");
        }
    }
}
