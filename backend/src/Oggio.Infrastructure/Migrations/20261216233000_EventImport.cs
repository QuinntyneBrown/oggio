using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <summary>The one way an operator writes to production: imported facts for an approved source.</summary>
    public partial class EventImport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider != "Microsoft.EntityFrameworkCore.SqlServer") return;
            // Writers hold EXECUTE only, so the approval and publication rules are checked here too.
            migrationBuilder.Sql("""
                EXEC('CREATE PROCEDURE dbo.ApplyEventImport
                    @Id nvarchar(450), @Url nvarchar(max), @Imported nvarchar(max), @FormerId nvarchar(450) = NULL
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF NOT EXISTS (SELECT 1 FROM dbo.TransferSources WHERE Id = @Id AND Url = @Url AND Active = 1
                            AND Approved = 1 AND (Format NOT LIKE ''local-%'' OR Published = 1))
                        THROW 50001, ''The source is not approved for import.'', 1;
                    IF @FormerId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.TransferSources WHERE Id = @Id
                            AND FormerUrl IS NOT NULL AND (FormerUrl = @FormerId OR @FormerId LIKE ''sha256:%''))
                        THROW 50002, ''The former address does not belong to this source.'', 1;
                    UPDATE dbo.Feeds SET Imported = @Imported, Revision = NEWID() WHERE Id = @Id;
                    IF @@ROWCOUNT = 0
                        INSERT INTO dbo.Feeds (Id, Data, Imported, Revision) VALUES (@Id, ''null'', @Imported, NEWID());
                    UPDATE dbo.Feeds SET Imported = NULL, Revision = NEWID() WHERE Id = @FormerId AND Imported IS NOT NULL;
                END');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
                migrationBuilder.Sql("DROP PROCEDURE dbo.ApplyEventImport;");
        }
    }
}
