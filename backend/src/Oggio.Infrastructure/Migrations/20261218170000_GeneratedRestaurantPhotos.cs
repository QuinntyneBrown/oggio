using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class GeneratedRestaurantPhotos : Migration
    {
        // A procedure must be the first statement of its batch.
        private static string Batch(string sql) => $"EXEC('{sql.Replace("'", "''")}');";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider != "Microsoft.EntityFrameworkCore.SqlServer") return;
            // og adds a generated photo through this procedure alone (L2-382): the model and prompt are recorded, the
            // photo is labelled generated to families, and it is the cover only when the restaurant had no photo.
            migrationBuilder.Sql(Batch("""
                CREATE PROCEDURE dbo.AddGeneratedRestaurantPhoto
                    @RestaurantId uniqueidentifier, @PhotoId uniqueidentifier, @Bytes varbinary(max), @ContentType nvarchar(max),
                    @Alt nvarchar(300), @Model nvarchar(100), @Prompt nvarchar(1000), @UpdatedTicks bigint, @UpdatedBy nvarchar(254)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;
                    IF NOT EXISTS (SELECT 1 FROM dbo.Restaurants WHERE Id = @RestaurantId)
                        OR LTRIM(RTRIM(@Alt)) = '' OR LTRIM(RTRIM(@Model)) = '' OR LTRIM(RTRIM(@Prompt)) = ''
                        OR @ContentType NOT IN ('image/jpeg', 'image/png') OR DATALENGTH(@Bytes) = 0
                        OR EXISTS (SELECT 1 FROM dbo.AdminPhotos WHERE Id = @PhotoId)
                        BEGIN SELECT 0; RETURN; END
                    BEGIN TRANSACTION;
                    INSERT INTO dbo.AdminPhotos (Id, Bytes, ContentType) VALUES (@PhotoId, @Bytes, @ContentType);
                    INSERT INTO dbo.RestaurantPhotos (Id, RestaurantId, Position, IsCover, Alt, Origin, Model, Prompt)
                    SELECT @PhotoId, @RestaurantId, COALESCE(MAX(Position), -1) + 1, CASE WHEN COUNT(*) = 0 THEN 1 ELSE 0 END,
                        @Alt, 'generated', @Model, @Prompt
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
            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
                migrationBuilder.Sql("DROP PROCEDURE dbo.AddGeneratedRestaurantPhoto;");
        }
    }
}
