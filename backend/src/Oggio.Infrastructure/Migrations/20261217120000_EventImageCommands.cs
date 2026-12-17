using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <summary>
    /// The one way og adds or removes pictures in production (L2-350): a view of the Admin catalogue and two
    /// procedures. The image writer role holds nothing else in the Admin tables.
    /// </summary>
    public partial class EventImageCommands : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider != "Microsoft.EntityFrameworkCore.SqlServer") return;
            migrationBuilder.Sql("EXEC('CREATE VIEW dbo.ImageCatalogue AS SELECT Data, Version FROM dbo.AdminDocuments WHERE Id = ''catalogue''');");
            migrationBuilder.Sql("""
                EXEC('CREATE PROCEDURE dbo.AddEventImage
                    @Id uniqueidentifier, @Bytes varbinary(max), @ContentType nvarchar(20)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF @ContentType NOT IN (''image/jpeg'', ''image/png'') OR DATALENGTH(@Bytes) NOT BETWEEN 1 AND 8388608
                        THROW 50011, ''Only a JPEG or PNG up to 8 MiB can be added.'', 1;
                    INSERT INTO dbo.AdminPhotos (Id, Bytes, ContentType) VALUES (@Id, @Bytes, @ContentType);
                END');
                """);
            // og merges into the catalogue it read. A newer save, or a change to the Welcome pick, refuses it. A catalogue
            // no editor has saved yet is "{}", whose Welcome pick is the built-in original.
            migrationBuilder.Sql("""
                EXEC('CREATE PROCEDURE dbo.SaveEventImages
                    @Data nvarchar(max), @Expected uniqueidentifier, @Version uniqueidentifier
                AS
                BEGIN
                    SET NOCOUNT ON;
                    UPDATE dbo.AdminDocuments SET Data = @Data, Version = @Version
                    WHERE Id = ''catalogue'' AND Version = @Expected AND ISJSON(@Data) = 1
                        AND ISNULL(JSON_VALUE(@Data, ''$.DefaultId''), '''') = ISNULL(JSON_VALUE(Data, ''$.DefaultId''), ''charlie-brown-christmas'');
                    SELECT @@ROWCOUNT;
                END');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
                migrationBuilder.Sql("DROP PROCEDURE dbo.SaveEventImages; DROP PROCEDURE dbo.AddEventImage; DROP VIEW dbo.ImageCatalogue;");
        }
    }
}
