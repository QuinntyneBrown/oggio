using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TagCommands : Migration
    {
        // A procedure or a view must be the first statement of its batch.
        private static string Batch(string sql) => $"EXEC('{sql.Replace("'", "''")}');";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider != "Microsoft.EntityFrameworkCore.SqlServer") return;
            // og names a film by its number, so a tag reader sees the film feed's document and no other (L2-397).
            migrationBuilder.Sql(Batch("CREATE VIEW dbo.TaggableFilms AS SELECT Data FROM dbo.AdminDocuments WHERE Id = 'tmdb-films'"));
            // og changes the tags of one item through this procedure alone. @Add holds [{"key","label"}] and @Remove
            // holds keys. A change also changes the revision row, which is how every replica of the API learns of it.
            migrationBuilder.Sql(Batch("""
                CREATE PROCEDURE dbo.SetItemTags
                    @Kind nvarchar(10), @ItemId nvarchar(64), @Add nvarchar(max), @Remove nvarchar(max), @AddedBy nvarchar(254), @AddedTicks bigint
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;
                    IF @Kind NOT IN ('event', 'restaurant', 'film') OR LEN(@ItemId) = 0 OR ISJSON(@Add) <> 1 OR ISJSON(@Remove) <> 1
                        BEGIN SELECT 0; RETURN; END
                    BEGIN TRANSACTION;
                    DELETE FROM dbo.ItemTags WHERE Kind = @Kind AND ItemId = @ItemId AND [Key] IN (SELECT [value] FROM OPENJSON(@Remove));
                    DECLARE @Changed int = @@ROWCOUNT;
                    INSERT INTO dbo.ItemTags (Kind, ItemId, [Key], Label, AddedBy, AddedTicks)
                    SELECT @Kind, @ItemId, a.TagKey, a.Label, @AddedBy, @AddedTicks + a.Position
                    FROM (SELECT CAST(j.[key] AS int) AS Position, JSON_VALUE(j.[value], '$.key') AS TagKey, JSON_VALUE(j.[value], '$.label') AS Label
                          FROM OPENJSON(@Add) j) a
                    WHERE DATALENGTH(a.TagKey) BETWEEN 2 AND 120 AND DATALENGTH(a.Label) BETWEEN 2 AND 120
                        AND NOT EXISTS (SELECT 1 FROM dbo.ItemTags t WHERE t.Kind = @Kind AND t.ItemId = @ItemId AND t.[Key] = a.TagKey);
                    SET @Changed = @Changed + @@ROWCOUNT;
                    IF @Changed > 0
                    BEGIN
                        UPDATE dbo.AdminDocuments SET Data = '{"actor":"og"}', Version = NEWID() WHERE Id = 'item-tags';
                        IF @@ROWCOUNT = 0 INSERT INTO dbo.AdminDocuments (Id, Data, Version) VALUES ('item-tags', '{"actor":"og"}', NEWID());
                    END
                    COMMIT TRANSACTION;
                    SELECT @Changed;
                END
                """));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
                migrationBuilder.Sql("DROP PROCEDURE dbo.SetItemTags; DROP VIEW dbo.TaggableFilms;");
        }
    }
}
