using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oggio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RestaurantCommands : Migration
    {
        /// <inheritdoc />
        // A procedure must be the first statement of its batch.
        private static string Batch(string sql) => $"EXEC('{sql.Replace("'", "''")}');";

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider != "Microsoft.EntityFrameworkCore.SqlServer") return;
            // og changes one restaurant through these two procedures alone (L2-379). Publishing needs the same details
            // the admin API asks for, so a hand-run call cannot make an empty restaurant public.
            migrationBuilder.Sql(Batch("""
                CREATE PROCEDURE dbo.SetRestaurantStatus
                    @Id uniqueidentifier, @Status nvarchar(10), @UpdatedTicks bigint, @UpdatedBy nvarchar(254)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF @Status NOT IN ('draft', 'published', 'closed') BEGIN SELECT 0; RETURN; END
                    IF @Status = 'published' AND NOT EXISTS (
                        SELECT 1 FROM dbo.Restaurants
                        WHERE Id = @Id AND LTRIM(RTRIM(Name)) <> '' AND LTRIM(RTRIM(Cuisine)) <> '' AND LTRIM(RTRIM(Summary)) <> ''
                            AND LTRIM(RTRIM(Address)) <> '' AND LTRIM(RTRIM(Area)) <> '' AND Hours <> '[]')
                        BEGIN SELECT 0; RETURN; END
                    UPDATE dbo.Restaurants SET Status = @Status, UpdatedTicks = @UpdatedTicks, UpdatedBy = @UpdatedBy WHERE Id = @Id;
                    SELECT @@ROWCOUNT;
                END
                """));
            migrationBuilder.Sql(Batch("""
                CREATE PROCEDURE dbo.RemoveRestaurant @Id uniqueidentifier
                AS
                BEGIN
                    SET NOCOUNT ON;
                    DELETE FROM dbo.Restaurants WHERE Id = @Id;
                    SELECT @@ROWCOUNT;
                END
                """));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
                migrationBuilder.Sql("DROP PROCEDURE dbo.RemoveRestaurant; DROP PROCEDURE dbo.SetRestaurantStatus;");
        }
    }
}
