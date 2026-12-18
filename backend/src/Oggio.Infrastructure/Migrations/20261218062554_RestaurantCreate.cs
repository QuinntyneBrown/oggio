using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RestaurantCreate : Migration
    {
        /// <inheritdoc />
        // A procedure must be the first statement of its batch.
        private static string Batch(string sql) => $"EXEC('{sql.Replace("'", "''")}');";

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider != "Microsoft.EntityFrameworkCore.SqlServer") return;
            // og creates one draft through this procedure alone (L2-380). A link that any restaurant has used is refused.
            migrationBuilder.Sql(Batch("""
                CREATE PROCEDURE dbo.CreateRestaurant
                    @Id uniqueidentifier, @Slug nvarchar(80), @Name nvarchar(120), @Cuisine nvarchar(80), @Summary nvarchar(300),
                    @Description nvarchar(4000), @Address nvarchar(300), @Latitude float, @Longitude float, @Area nvarchar(80),
                    @TimeZone nvarchar(64), @PriceRange int, @Website nvarchar(500), @Phone nvarchar(40), @BookingLink nvarchar(500),
                    @FamilyDetails nvarchar(max), @DietaryOptions nvarchar(max), @Hours nvarchar(max), @UpdatedTicks bigint,
                    @UpdatedBy nvarchar(254)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;
                    IF LTRIM(RTRIM(@Name)) = '' OR EXISTS (SELECT 1 FROM dbo.RestaurantSlugs WHERE Slug = @Slug)
                        BEGIN SELECT 0; RETURN; END
                    BEGIN TRANSACTION;
                    INSERT INTO dbo.Restaurants (Id, Slug, Name, Cuisine, Summary, Description, Address, Latitude, Longitude, Area, TimeZone,
                        PriceRange, Website, Phone, BookingLink, Status, FamilyDetails, DietaryOptions, Hours, UpdatedTicks, UpdatedBy)
                    VALUES (@Id, @Slug, @Name, @Cuisine, @Summary, @Description, @Address, @Latitude, @Longitude, @Area, @TimeZone,
                        @PriceRange, @Website, @Phone, @BookingLink, 'draft', @FamilyDetails, @DietaryOptions, @Hours, @UpdatedTicks, @UpdatedBy);
                    INSERT INTO dbo.RestaurantSlugs (Slug, RestaurantId) VALUES (@Slug, @Id);
                    COMMIT;
                    SELECT 1;
                END
                """));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
                migrationBuilder.Sql("DROP PROCEDURE dbo.CreateRestaurant;");
        }
    }
}
