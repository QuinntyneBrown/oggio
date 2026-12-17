using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CollectionSubscriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sql = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            migrationBuilder.CreateTable(
                name: "CollectionSubscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    CollectionId = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    Email = table.Column<string>(type: sql ? "nvarchar(254)" : "TEXT", maxLength: 254, nullable: false),
                    AddressHash = table.Column<string>(type: sql ? "nvarchar(64)" : "TEXT", maxLength: 64, nullable: false),
                    SourcePage = table.Column<string>(type: sql ? "nvarchar(200)" : "TEXT", maxLength: 200, nullable: false),
                    SignedUpTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: false),
                    ConfirmSentTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: false),
                    ConfirmedTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: true),
                    LastSentTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollectionSubscriptions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CollectionSends",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    SubscriptionId = table.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
                    Kind = table.Column<string>(type: sql ? "nvarchar(8)" : "TEXT", maxLength: 8, nullable: false),
                    Date = table.Column<DateOnly>(type: sql ? "date" : "TEXT", nullable: false),
                    State = table.Column<string>(type: sql ? "nvarchar(8)" : "TEXT", maxLength: 8, nullable: false),
                    Attempts = table.Column<int>(type: sql ? "int" : "INTEGER", nullable: false),
                    CreatedTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: false),
                    NextAttemptTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: true),
                    EndedTicks = table.Column<long>(type: sql ? "bigint" : "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollectionSends", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CollectionSends_CollectionSubscriptions_SubscriptionId",
                        column: x => x.SubscriptionId,
                        principalTable: "CollectionSubscriptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CollectionSends_State_NextAttemptTicks",
                table: "CollectionSends",
                columns: new[] { "State", "NextAttemptTicks" });

            migrationBuilder.CreateIndex(
                name: "IX_CollectionSends_SubscriptionId_Kind_Date",
                table: "CollectionSends",
                columns: new[] { "SubscriptionId", "Kind", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CollectionSubscriptions_AddressHash",
                table: "CollectionSubscriptions",
                column: "AddressHash");

            migrationBuilder.CreateIndex(
                name: "IX_CollectionSubscriptions_CollectionId_Email",
                table: "CollectionSubscriptions",
                columns: new[] { "CollectionId", "Email" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CollectionSends");

            migrationBuilder.DropTable(
                name: "CollectionSubscriptions");
        }
    }
}
