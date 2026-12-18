using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Restaurants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            migrationBuilder.CreateTable(
                name: "Restaurants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    Slug = table.Column<string>(type: sql ? "nvarchar(80)" : "TEXT", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: sql ? "nvarchar(120)" : "TEXT", maxLength: 120, nullable: false),
                    Cuisine = table.Column<string>(type: sql ? "nvarchar(80)" : "TEXT", maxLength: 80, nullable: false),
                    Summary = table.Column<string>(type: sql ? "nvarchar(300)" : "TEXT", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: sql ? "nvarchar(4000)" : "TEXT", maxLength: 4000, nullable: false),
                    Address = table.Column<string>(type: sql ? "nvarchar(300)" : "TEXT", maxLength: 300, nullable: false),
                    Latitude = table.Column<double>(type: sql ? "float" : "REAL", nullable: true),
                    Longitude = table.Column<double>(type: sql ? "float" : "REAL", nullable: true),
                    Area = table.Column<string>(type: sql ? "nvarchar(80)" : "TEXT", maxLength: 80, nullable: false),
                    TimeZone = table.Column<string>(type: sql ? "nvarchar(64)" : "TEXT", maxLength: 64, nullable: false),
                    PriceRange = table.Column<int>(type: sql ? "int" : "INTEGER", nullable: true),
                    Website = table.Column<string>(type: sql ? "nvarchar(500)" : "TEXT", maxLength: 500, nullable: false),
                    Phone = table.Column<string>(type: sql ? "nvarchar(40)" : "TEXT", maxLength: 40, nullable: false),
                    BookingLink = table.Column<string>(type: sql ? "nvarchar(500)" : "TEXT", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: sql ? "nvarchar(10)" : "TEXT", maxLength: 10, nullable: false),
                    FamilyDetails = table.Column<string>(type: sql ? "nvarchar(max)" : "TEXT", nullable: false),
                    DietaryOptions = table.Column<string>(type: sql ? "nvarchar(max)" : "TEXT", nullable: false),
                    Hours = table.Column<string>(type: sql ? "nvarchar(max)" : "TEXT", nullable: false),
                    UpdatedTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: false),
                    UpdatedBy = table.Column<string>(type: sql ? "nvarchar(254)" : "TEXT", maxLength: 254, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Restaurants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RestaurantSlugs",
                columns: table => new
                {
                    Slug = table.Column<string>(type: sql ? "nvarchar(80)" : "TEXT", maxLength: 80, nullable: false),
                    RestaurantId = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestaurantSlugs", x => x.Slug);
                    table.ForeignKey(
                        name: "FK_RestaurantSlugs_Restaurants_RestaurantId",
                        column: x => x.RestaurantId,
                        principalTable: "Restaurants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Restaurants_Slug",
                table: "Restaurants",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Restaurants_Status_Area",
                table: "Restaurants",
                columns: new[] { "Status", "Area" });

            migrationBuilder.CreateIndex(
                name: "IX_RestaurantSlugs_RestaurantId",
                table: "RestaurantSlugs",
                column: "RestaurantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RestaurantSlugs");

            migrationBuilder.DropTable(
                name: "Restaurants");
        }
    }
}
