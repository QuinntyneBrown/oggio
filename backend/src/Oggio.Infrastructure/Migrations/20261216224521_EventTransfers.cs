using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EventTransfers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var server = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            var text = server ? "nvarchar(max)" : "TEXT";
            var guid = server ? "uniqueidentifier" : "TEXT";
            var flag = server ? "bit" : "INTEGER";

            migrationBuilder.AddColumn<string>(name: "Imported", table: "Feeds", type: text, nullable: true);
            // The previous release can still insert rows while this one rolls out, so the database supplies a value.
            if (server)
                migrationBuilder.Sql("ALTER TABLE [Feeds] ADD [Revision] uniqueidentifier NOT NULL CONSTRAINT [DF_Feeds_Revision] DEFAULT NEWID();");
            else
            {
                migrationBuilder.AddColumn<Guid>(name: "Revision", table: "Feeds", type: guid, nullable: false,
                    defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));
                migrationBuilder.Sql("UPDATE Feeds SET Revision = upper(hex(randomblob(4)) || '-' || hex(randomblob(2)) || '-' || " +
                    "hex(randomblob(2)) || '-' || hex(randomblob(2)) || '-' || hex(randomblob(6)));");
            }

            migrationBuilder.CreateTable(
                name: "TransferSources",
                columns: table => new
                {
                    Id = table.Column<string>(type: server ? "nvarchar(450)" : "TEXT", maxLength: 450, nullable: false),
                    Url = table.Column<string>(type: text, nullable: false),
                    FormerUrl = table.Column<string>(type: text, nullable: true),
                    Format = table.Column<string>(type: server ? "nvarchar(40)" : "TEXT", maxLength: 40, nullable: false),
                    Active = table.Column<bool>(type: flag, nullable: false),
                    Approved = table.Column<bool>(type: flag, nullable: false),
                    Published = table.Column<bool>(type: flag, nullable: false),
                    Managed = table.Column<bool>(type: flag, nullable: false),
                    Revision = table.Column<Guid>(type: guid, nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_TransferSources", x => x.Id));

            // Operators read these views. They leave out health history and fetch state.
            if (server)
            {
                migrationBuilder.Sql("EXEC('CREATE VIEW dbo.TransferFeeds AS SELECT Id, Data, CheckedAt, Imported, Revision FROM dbo.Feeds');");
                migrationBuilder.Sql("EXEC('CREATE VIEW dbo.TransferSourceDirectory AS SELECT Id, Url, FormerUrl, Format, Active, Approved, Published, Managed, Revision FROM dbo.TransferSources');");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
            {
                migrationBuilder.Sql("DROP VIEW dbo.TransferFeeds; DROP VIEW dbo.TransferSourceDirectory;");
                migrationBuilder.Sql("ALTER TABLE [Feeds] DROP CONSTRAINT [DF_Feeds_Revision];");
            }
            migrationBuilder.DropTable(name: "TransferSources");
            migrationBuilder.DropColumn(name: "Imported", table: "Feeds");
            migrationBuilder.DropColumn(name: "Revision", table: "Feeds");
        }
    }
}
