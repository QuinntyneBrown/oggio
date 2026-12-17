using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <summary>
    /// What og needs to read and update collections in production (L2-362): a view of the score families see for each
    /// event, and two procedures that save the collections document. One keeps what families see as it is. The other
    /// can publish or schedule, and only the collection publisher role may run it.
    /// </summary>
    public partial class CollectionCommands : Migration
    {
        // A copy read before a newer save is refused, and so is a document that adds or removes a collection or takes
        // an address from the collection that holds it. Text is compared as bytes, so a change of case counts.
        private static string Save(string name, bool publish) => $"""
            CREATE PROCEDURE dbo.{name}
                @Data nvarchar(max), @Expected uniqueidentifier, @Version uniqueidentifier
            AS
            BEGIN
                SET NOCOUNT ON;
                DECLARE @Current nvarchar(max) =
                    (SELECT Data FROM dbo.AdminDocuments WITH (UPDLOCK, HOLDLOCK) WHERE Id = 'collections' AND Version = @Expected);
                IF @Current IS NULL OR ISJSON(@Data) <> 1
                    OR EXISTS (
                        SELECT 1 FROM OPENJSON(@Data, '$.Collections') n
                        FULL JOIN OPENJSON(@Current, '$.Collections') o
                            ON JSON_VALUE(n.value, '$.Id') = JSON_VALUE(o.value, '$.Id')
                        WHERE n.[key] IS NULL OR o.[key] IS NULL{(publish ? "" : Unseen)})
                    OR EXISTS (
                        SELECT 1 FROM OPENJSON(@Current, '$.Slugs') o
                        LEFT JOIN OPENJSON(@Data, '$.Slugs') n ON n.[key] = o.[key]
                        WHERE (n.[key] IS NULL AND NOT EXISTS (
                                SELECT 1 FROM OPENJSON(@Current, '$.Collections') c
                                WHERE JSON_VALUE(c.value, '$.UnpublishedSlug') COLLATE Latin1_General_BIN2 = o.[key]))
                            OR (n.[key] IS NOT NULL AND ISNULL(n.value, N'') <> ISNULL(o.value, N'')))
                BEGIN
                    SELECT 0;
                    RETURN;
                END
                UPDATE dbo.AdminDocuments SET Data = @Data, Version = @Version WHERE Id = 'collections' AND Version = @Expected;
                SELECT @@ROWCOUNT;
            END
            """;

        // Nothing families see, or will see on a schedule, may change: a published version, when it was published, a
        // schedule, or any part of a collection that is scheduled to go live by itself.
        private const string Unseen = """

                            OR CAST(ISNULL(JSON_QUERY(n.value, '$.Live'), N'') AS varbinary(max))
                                <> CAST(ISNULL(JSON_QUERY(o.value, '$.Live'), N'') AS varbinary(max))
                            OR CAST(ISNULL(JSON_VALUE(n.value, '$.PublishedAt'), N'') AS varbinary(max))
                                <> CAST(ISNULL(JSON_VALUE(o.value, '$.PublishedAt'), N'') AS varbinary(max))
                            OR CAST(ISNULL(JSON_VALUE(n.value, '$.GoesLiveAt'), N'') AS varbinary(max))
                                <> CAST(ISNULL(JSON_VALUE(o.value, '$.GoesLiveAt'), N'') AS varbinary(max))
                            OR (JSON_VALUE(o.value, '$.GoesLiveAt') IS NOT NULL
                                AND CAST(n.value AS varbinary(max)) <> CAST(o.value AS varbinary(max)))
            """;

        // A view or a procedure must be the first statement of its batch.
        private static string Batch(string sql) => $"EXEC('{sql.Replace("'", "''")}');";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider != "Microsoft.EntityFrameworkCore.SqlServer") return;
            // The number alone: an admin's override, or the engine's. Notes and evidence stay out of reach.
            migrationBuilder.Sql(Batch("""
                CREATE VIEW dbo.CollectionScores AS
                SELECT Id, COALESCE(TRY_CONVERT(int, JSON_VALUE(Data, '$.Override')),
                    TRY_CONVERT(int, JSON_VALUE(Data, '$.Engine.Number'))) AS Live
                FROM dbo.EventScores
                """));
            migrationBuilder.Sql(Batch(Save("SaveCollectionEdits", publish: false)));
            migrationBuilder.Sql(Batch(Save("PublishCollections", publish: true)));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
                migrationBuilder.Sql("DROP PROCEDURE dbo.PublishCollections; DROP PROCEDURE dbo.SaveCollectionEdits; DROP VIEW dbo.CollectionScores;");
        }
    }
}
