using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RestaurantPhotoCommands : Migration
    {
        /// <inheritdoc />
        // A procedure must be the first statement of its batch.
        private static string Batch(string sql) => $"EXEC('{sql.Replace("'", "''")}');";

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider != "Microsoft.EntityFrameworkCore.SqlServer") return;
            // og adds and removes one photo through these two procedures alone (L2-382). A photo is a checked image of a
            // known type with alt text. Removing one leaves its bytes in AdminPhotos, as the catalogue keeps them.
            migrationBuilder.Sql(Batch("""
                CREATE PROCEDURE dbo.AddRestaurantPhoto
                    @RestaurantId uniqueidentifier, @PhotoId uniqueidentifier, @Bytes varbinary(max), @ContentType nvarchar(max),
                    @Alt nvarchar(300), @Cover bit, @UpdatedTicks bigint, @UpdatedBy nvarchar(254)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;
                    IF NOT EXISTS (SELECT 1 FROM dbo.Restaurants WHERE Id = @RestaurantId)
                        OR LTRIM(RTRIM(@Alt)) = '' OR @ContentType NOT IN ('image/jpeg', 'image/png') OR DATALENGTH(@Bytes) = 0
                        OR EXISTS (SELECT 1 FROM dbo.AdminPhotos WHERE Id = @PhotoId)
                        BEGIN SELECT 0; RETURN; END
                    BEGIN TRANSACTION;
                    DECLARE @First bit = CASE WHEN EXISTS (SELECT 1 FROM dbo.RestaurantPhotos WHERE RestaurantId = @RestaurantId) THEN 0 ELSE 1 END;
                    IF @Cover = 1 OR @First = 1 UPDATE dbo.RestaurantPhotos SET IsCover = 0 WHERE RestaurantId = @RestaurantId;
                    INSERT INTO dbo.AdminPhotos (Id, Bytes, ContentType) VALUES (@PhotoId, @Bytes, @ContentType);
                    INSERT INTO dbo.RestaurantPhotos (Id, RestaurantId, Position, IsCover, Alt, Origin, Model, Prompt)
                    SELECT @PhotoId, @RestaurantId, COALESCE(MAX(Position), -1) + 1, CASE WHEN @Cover = 1 OR @First = 1 THEN 1 ELSE 0 END,
                        @Alt, 'upload', '', ''
                    FROM dbo.RestaurantPhotos WHERE RestaurantId = @RestaurantId;
                    UPDATE dbo.Restaurants SET UpdatedTicks = @UpdatedTicks, UpdatedBy = @UpdatedBy WHERE Id = @RestaurantId;
                    COMMIT;
                    SELECT 1;
                END
                """));
            migrationBuilder.Sql(Batch("""
                CREATE PROCEDURE dbo.RemoveRestaurantPhoto
                    @RestaurantId uniqueidentifier, @PhotoId uniqueidentifier, @UpdatedTicks bigint, @UpdatedBy nvarchar(254)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;
                    IF NOT EXISTS (SELECT 1 FROM dbo.RestaurantPhotos WHERE Id = @PhotoId AND RestaurantId = @RestaurantId)
                        BEGIN SELECT 0; RETURN; END
                    BEGIN TRANSACTION;
                    DELETE FROM dbo.RestaurantPhotos WHERE Id = @PhotoId AND RestaurantId = @RestaurantId;
                    -- The cover passes to the next photo, so a restaurant with photos always has one.
                    UPDATE dbo.RestaurantPhotos SET IsCover = 1
                    WHERE Id = (SELECT TOP 1 Id FROM dbo.RestaurantPhotos WHERE RestaurantId = @RestaurantId ORDER BY Position)
                        AND NOT EXISTS (SELECT 1 FROM dbo.RestaurantPhotos WHERE RestaurantId = @RestaurantId AND IsCover = 1);
                    UPDATE dbo.Restaurants SET UpdatedTicks = @UpdatedTicks, UpdatedBy = @UpdatedBy WHERE Id = @RestaurantId;
                    COMMIT;
                    SELECT 1;
                END
                """));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
                migrationBuilder.Sql("DROP PROCEDURE dbo.RemoveRestaurantPhoto; DROP PROCEDURE dbo.AddRestaurantPhoto;");
        }
    }
}
