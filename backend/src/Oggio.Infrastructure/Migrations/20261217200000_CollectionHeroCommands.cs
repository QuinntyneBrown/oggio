using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <summary>
    /// The one way og changes collections in production (L2-357): a view of the collections document and two
    /// procedures. The collection writer role holds nothing else in the Admin tables.
    /// </summary>
    public partial class CollectionHeroCommands : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider != "Microsoft.EntityFrameworkCore.SqlServer") return;
            migrationBuilder.Sql("EXEC('CREATE VIEW dbo.CollectionBook AS SELECT Data, Version FROM dbo.AdminDocuments WHERE Id = ''collections''');");
            migrationBuilder.Sql("""
                EXEC('CREATE PROCEDURE dbo.AddCollectionHero
                    @Id uniqueidentifier, @Bytes varbinary(max), @ContentType nvarchar(20)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF @ContentType NOT IN (''image/jpeg'', ''image/png'') OR DATALENGTH(@Bytes) NOT BETWEEN 1 AND 8388608
                        THROW 50011, ''Only a JPEG or PNG up to 8 MiB can be added.'', 1;
                    INSERT INTO dbo.AdminPhotos (Id, Bytes, ContentType) VALUES (@Id, @Bytes, @ContentType);
                END');
                """);
            // og sets a draft's hero on the copy it read. A newer save refuses it, and so does any change to what
            // families see or will see on a schedule: an address, a published version, a schedule, or the set of
            // collections. Text is compared as bytes, so a change of case or of trailing spaces counts.
            migrationBuilder.Sql("""
                EXEC('CREATE PROCEDURE dbo.SaveCollectionHero
                    @Data nvarchar(max), @Expected uniqueidentifier, @Version uniqueidentifier
                AS
                BEGIN
                    SET NOCOUNT ON;
                    DECLARE @Current nvarchar(max) =
                        (SELECT Data FROM dbo.AdminDocuments WITH (UPDLOCK, HOLDLOCK) WHERE Id = ''collections'' AND Version = @Expected);
                    IF @Current IS NULL OR ISJSON(@Data) <> 1
                        OR CAST(ISNULL(JSON_QUERY(@Data, ''$.Slugs''), N'''') AS varbinary(max))
                            <> CAST(ISNULL(JSON_QUERY(@Current, ''$.Slugs''), N'''') AS varbinary(max))
                        OR EXISTS (
                            SELECT 1 FROM OPENJSON(@Data, ''$.Collections'') n
                            FULL JOIN OPENJSON(@Current, ''$.Collections'') o
                                ON JSON_VALUE(n.value, ''$.Id'') = JSON_VALUE(o.value, ''$.Id'')
                            WHERE n.[key] IS NULL OR o.[key] IS NULL
                                OR CAST(ISNULL(JSON_QUERY(n.value, ''$.Live''), N'''') AS varbinary(max))
                                    <> CAST(ISNULL(JSON_QUERY(o.value, ''$.Live''), N'''') AS varbinary(max))
                                OR CAST(ISNULL(JSON_VALUE(n.value, ''$.PublishedAt''), N'''') AS varbinary(max))
                                    <> CAST(ISNULL(JSON_VALUE(o.value, ''$.PublishedAt''), N'''') AS varbinary(max))
                                OR CAST(ISNULL(JSON_VALUE(n.value, ''$.GoesLiveAt''), N'''') AS varbinary(max))
                                    <> CAST(ISNULL(JSON_VALUE(o.value, ''$.GoesLiveAt''), N'''') AS varbinary(max)))
                    BEGIN
                        SELECT 0;
                        RETURN;
                    END
                    UPDATE dbo.AdminDocuments SET Data = @Data, Version = @Version WHERE Id = ''collections'' AND Version = @Expected;
                    SELECT @@ROWCOUNT;
                END');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
                migrationBuilder.Sql("DROP PROCEDURE dbo.SaveCollectionHero; DROP PROCEDURE dbo.AddCollectionHero; DROP VIEW dbo.CollectionBook;");
        }
    }
}
