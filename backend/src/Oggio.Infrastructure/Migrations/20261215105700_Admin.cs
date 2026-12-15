using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Admin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            var key = sql ? "nvarchar(64)" : "TEXT";
            var text = sql ? "nvarchar(max)" : "TEXT";
            var guid = sql ? "uniqueidentifier" : "TEXT";
            migrationBuilder.CreateTable(
                name: "AdminDocuments",
                columns: table => new
                {
                    Id = table.Column<string>(type: key, maxLength: 64, nullable: false),
                    Data = table.Column<string>(type: text, nullable: false),
                    Version = table.Column<Guid>(type: guid, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminDocuments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AdminPhotos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: guid, nullable: false),
                    Bytes = table.Column<byte[]>(type: sql ? "varbinary(max)" : "BLOB", nullable: false),
                    ContentType = table.Column<string>(type: text, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminPhotos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DataProtectionKeys",
                columns: table => new
                {
                    Id = table.Column<int>(type: sql ? "int" : "INTEGER", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1")
                        .Annotation("Sqlite:Autoincrement", true),
                    FriendlyName = table.Column<string>(type: text, nullable: true),
                    Xml = table.Column<string>(type: text, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataProtectionKeys", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "AdminDocuments",
                columns: new[] { "Id", "Data", "Version" },
                columnTypes: new[] { key, text, guid },
                values: new object[,]
                {
                    { "catalogue", "{}", new Guid("00000000-0000-0000-0000-000000000000") },
                    { "directory", "[]", new Guid("00000000-0000-0000-0000-000000000000") }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdminDocuments");

            migrationBuilder.DropTable(
                name: "AdminPhotos");

            migrationBuilder.DropTable(
                name: "DataProtectionKeys");
        }
    }
}
