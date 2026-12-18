using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TagStyles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // L2-400: a tag's colour and what it means, kept by the tag's key.
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            migrationBuilder.CreateTable(
                name: "TagStyles",
                columns: table => new
                {
                    Key = table.Column<string>(type: sql ? "nvarchar(60)" : "TEXT", maxLength: 60, nullable: false),
                    Colour = table.Column<string>(type: sql ? "nvarchar(8)" : "TEXT", maxLength: 8, nullable: false),
                    Meaning = table.Column<string>(type: sql ? "nvarchar(200)" : "TEXT", maxLength: 200, nullable: false),
                    UpdatedBy = table.Column<string>(type: sql ? "nvarchar(254)" : "TEXT", maxLength: 254, nullable: false),
                    UpdatedTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TagStyles", x => x.Key);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TagStyles");
        }
    }
}
