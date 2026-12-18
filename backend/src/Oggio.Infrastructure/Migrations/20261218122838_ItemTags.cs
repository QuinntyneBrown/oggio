using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ItemTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // L2-391: tags are kept beside events, restaurants and films, under the item's ID.
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            migrationBuilder.CreateTable(
                name: "ItemTags",
                columns: table => new
                {
                    Kind = table.Column<string>(type: sql ? "nvarchar(16)" : "TEXT", maxLength: 16, nullable: false),
                    ItemId = table.Column<string>(type: sql ? "nvarchar(64)" : "TEXT", maxLength: 64, nullable: false),
                    Key = table.Column<string>(type: sql ? "nvarchar(60)" : "TEXT", maxLength: 60, nullable: false),
                    Label = table.Column<string>(type: sql ? "nvarchar(60)" : "TEXT", maxLength: 60, nullable: false),
                    AddedBy = table.Column<string>(type: sql ? "nvarchar(254)" : "TEXT", maxLength: 254, nullable: false),
                    AddedTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemTags", x => new { x.Kind, x.ItemId, x.Key });
                });

            migrationBuilder.CreateIndex(
                name: "IX_ItemTags_Key",
                table: "ItemTags",
                column: "Key");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ItemTags");
        }
    }
}
