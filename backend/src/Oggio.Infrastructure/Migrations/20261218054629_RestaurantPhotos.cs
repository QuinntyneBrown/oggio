using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RestaurantPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            migrationBuilder.CreateTable(
                name: "RestaurantPhotos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    RestaurantId = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    Position = table.Column<int>(type: sql ? "int" : "INTEGER", nullable: false),
                    IsCover = table.Column<bool>(type: sql ? "bit" : "INTEGER", nullable: false),
                    Alt = table.Column<string>(type: sql ? "nvarchar(300)" : "TEXT", maxLength: 300, nullable: false),
                    Origin = table.Column<string>(type: sql ? "nvarchar(10)" : "TEXT", maxLength: 10, nullable: false),
                    Model = table.Column<string>(type: sql ? "nvarchar(100)" : "TEXT", maxLength: 100, nullable: false),
                    Prompt = table.Column<string>(type: sql ? "nvarchar(2000)" : "TEXT", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestaurantPhotos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RestaurantPhotos_Restaurants_RestaurantId",
                        column: x => x.RestaurantId,
                        principalTable: "Restaurants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantPhotos_RestaurantId_Position",
                table: "RestaurantPhotos",
                columns: new[] { "RestaurantId", "Position" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RestaurantPhotos");
        }
    }
}
