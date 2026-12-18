using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SameRestaurantPhotoOnce : Migration
    {
        // A procedure must be the first statement of its batch.
        private static string Batch(string sql) => $"EXEC('{sql.Replace("'", "''")}');";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider != "Microsoft.EntityFrameworkCore.SqlServer") return;
            // The same checked picture is added to a restaurant once (L2-382 criterion 8). The procedure answers 2 when the
            // restaurant already holds these bytes and changes nothing, so og can say so.
            migrationBuilder.Sql(Batch("""
                ALTER PROCEDURE dbo.AddRestaurantPhoto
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
                    IF EXISTS (SELECT 1 FROM dbo.RestaurantPhotos r JOIN dbo.AdminPhotos a ON a.Id = r.Id
                               WHERE r.RestaurantId = @RestaurantId AND DATALENGTH(a.Bytes) = DATALENGTH(@Bytes) AND a.Bytes = @Bytes)
                        BEGIN SELECT 2; RETURN; END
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
