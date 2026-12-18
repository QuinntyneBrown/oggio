using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TagRenameProcedures : Migration
    {
        // A procedure must be the first statement of its batch.
        private static string Batch(string sql) => $"EXEC('{sql.Replace("'", "''")}');";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider != "Microsoft.EntityFrameworkCore.SqlServer") return;
            // L2-401: og renames a tag on every item through this procedure alone. Rows of items that already carry the
            // new key go, the rest move to it in @Label, and the style moves unless the new key is in use, whose style
            // is kept. Who first added each row, and when, stays. The revision row tells every replica of the API.
            migrationBuilder.Sql(Batch("""
                CREATE PROCEDURE dbo.RenameItemTag
                    @From nvarchar(60), @To nvarchar(60), @Label nvarchar(60), @By nvarchar(254)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;
                    IF LEN(@From) = 0 OR LEN(@To) = 0 OR LEN(@Label) = 0 BEGIN SELECT 0; RETURN; END
                    BEGIN TRANSACTION;
                    DECLARE @Changed int = (SELECT COUNT(*) FROM dbo.ItemTags WHERE [Key] = @From);
                    DECLARE @InUse bit = CASE WHEN @From <> @To AND EXISTS (SELECT 1 FROM dbo.ItemTags WHERE [Key] = @To) THEN 1 ELSE 0 END;
                    IF @From <> @To
                        DELETE f FROM dbo.ItemTags f WHERE f.[Key] = @From
                            AND EXISTS (SELECT 1 FROM dbo.ItemTags t WHERE t.Kind = f.Kind AND t.ItemId = f.ItemId AND t.[Key] = @To);
                    UPDATE dbo.ItemTags SET [Key] = @To, Label = @Label WHERE [Key] = @From;
                    IF @From <> @To
                    BEGIN
                        IF @InUse = 0 AND NOT EXISTS (SELECT 1 FROM dbo.TagStyles WHERE [Key] = @To)
                            UPDATE dbo.TagStyles SET [Key] = @To, UpdatedBy = @By WHERE [Key] = @From;
                        DELETE FROM dbo.TagStyles WHERE [Key] = @From;
                    END
                    IF @Changed > 0
                    BEGIN
                        UPDATE dbo.AdminDocuments SET Data = '{"actor":"og"}', Version = NEWID() WHERE Id = 'item-tags';
                        IF @@ROWCOUNT = 0 INSERT INTO dbo.AdminDocuments (Id, Data, Version) VALUES ('item-tags', '{"actor":"og"}', NEWID());
                    END
                    COMMIT TRANSACTION;
                    SELECT @Changed;
                END
                """));
            // L2-401: og deletes a tag from every item, with its style, through this procedure alone.
            migrationBuilder.Sql(Batch("""
                CREATE PROCEDURE dbo.DeleteItemTag
                    @Key nvarchar(60), @By nvarchar(254)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;
                    IF LEN(@Key) = 0 BEGIN SELECT 0; RETURN; END
                    BEGIN TRANSACTION;
                    DELETE FROM dbo.ItemTags WHERE [Key] = @Key;
                    DECLARE @Changed int = @@ROWCOUNT;
                    DELETE FROM dbo.TagStyles WHERE [Key] = @Key;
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
                migrationBuilder.Sql("DROP PROCEDURE dbo.RenameItemTag; DROP PROCEDURE dbo.DeleteItemTag;");
        }
    }
}
