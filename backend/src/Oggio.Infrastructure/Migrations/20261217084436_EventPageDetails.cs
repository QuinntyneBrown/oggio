using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EventPageDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var server = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            migrationBuilder.CreateTable(
                name: "EventDetails",
                columns: table => new
                {
                    EventId = table.Column<string>(type: server ? "nvarchar(64)" : "TEXT", maxLength: 64, nullable: false),
                    Key = table.Column<string>(type: server ? "nvarchar(40)" : "TEXT", maxLength: 40, nullable: false),
                    Value = table.Column<string>(type: server ? "nvarchar(max)" : "TEXT", nullable: false),
                    Version = table.Column<Guid>(type: server ? "uniqueidentifier" : "TEXT", nullable: false),
                    History = table.Column<string>(type: server ? "nvarchar(max)" : "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventDetails", x => new { x.EventId, x.Key });
                });
            if (server)
            {
                migrationBuilder.Sql("CREATE VIEW dbo.TransferEventDetails AS SELECT EventId, [Key], Value FROM dbo.EventDetails");
                migrationBuilder.Sql("""
                    CREATE PROCEDURE dbo.AddEventDetail @id nvarchar(64), @key nvarchar(40), @value nvarchar(max)
                    AS
                    BEGIN
                      IF NOT EXISTS (SELECT 1 FROM dbo.EventDetails WITH (UPDLOCK,HOLDLOCK) WHERE EventId=@id AND [Key]=@key)
                        INSERT dbo.EventDetails (EventId, [Key], Value, Version, History)
                        SELECT @id, @key, @value, COALESCE((SELECT TOP 1 Version FROM dbo.EventDetails WHERE EventId=@id), NEWID()), N''
                    END
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
            {
                migrationBuilder.Sql("DROP PROCEDURE dbo.AddEventDetail");
                migrationBuilder.Sql("DROP VIEW dbo.TransferEventDetails");
            }
            migrationBuilder.DropTable(
                name: "EventDetails");
        }
    }
}
