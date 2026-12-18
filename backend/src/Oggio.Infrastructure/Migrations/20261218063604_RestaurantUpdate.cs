using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RestaurantUpdate : Migration
    {
        /// <inheritdoc />
        // A procedure must be the first statement of its batch.
        private static string Batch(string sql) => $"EXEC('{sql.Replace("'", "''")}');";

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider != "Microsoft.EntityFrameworkCore.SqlServer") return;
            // og saves an edited export through this procedure alone (L2-381). It changes the restaurant only while it is still
            // at the version the export held, and never its link or status.
            migrationBuilder.Sql(Batch("""
                CREATE PROCEDURE dbo.UpdateRestaurant
                    @Id uniqueidentifier, @Expected bigint, @Name nvarchar(120), @Cuisine nvarchar(80), @Summary nvarchar(300),
                    @Description nvarchar(4000), @Address nvarchar(300), @Latitude float, @Longitude float, @Area nvarchar(80),
                    @TimeZone nvarchar(64), @PriceRange int, @Website nvarchar(500), @Phone nvarchar(40), @BookingLink nvarchar(500),
                    @FamilyDetails nvarchar(max), @DietaryOptions nvarchar(max), @Hours nvarchar(max), @UpdatedTicks bigint,
                    @UpdatedBy nvarchar(254)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF LTRIM(RTRIM(@Name)) = '' BEGIN SELECT 0; RETURN; END
                    UPDATE dbo.Restaurants SET Name = @Name, Cuisine = @Cuisine, Summary = @Summary, Description = @Description,
                        Address = @Address, Latitude = @Latitude, Longitude = @Longitude, Area = @Area, TimeZone = @TimeZone,
                        PriceRange = @PriceRange, Website = @Website, Phone = @Phone, BookingLink = @BookingLink,
                        FamilyDetails = @FamilyDetails, DietaryOptions = @DietaryOptions, Hours = @Hours,
                        UpdatedTicks = @UpdatedTicks, UpdatedBy = @UpdatedBy
                    WHERE Id = @Id AND UpdatedTicks = @Expected;
                    SELECT @@ROWCOUNT;
                END
                """));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
                migrationBuilder.Sql("DROP PROCEDURE dbo.UpdateRestaurant;");
        }
    }
}
