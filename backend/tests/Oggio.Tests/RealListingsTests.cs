// Acceptance Test
// Traces to: L2-052
// Description: Verify the API reads only stored public listings, even with a legacy sample setting.
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class RealListingsTests
{
    // L2-052. Exercise the real application registration, without FamilyHost's test doubles.
    [Fact]
    public async Task DevelopmentUsesOnlyStoredListingsEvenWithLegacySampleSetting()
    {
        var directory = Directory.CreateTempSubdirectory();
        var file = Path.Combine(directory.FullName, "test.db");
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            await using var host = factory.WithWebHostBuilder(builder => builder
                .UseEnvironment("Development")
                .UseSetting("LocalDatabase", file)
                .UseSetting("Samples", "true"));
            await using var scope = host.Services.CreateAsyncScope();
            var listings = scope.ServiceProvider.GetRequiredService<IListings>();
            Assert.IsType<FeedStore>(listings);
            Assert.Empty(await listings.Read(CancellationToken.None));
        }
        finally
        {
            // Release this test's pooled file handles before Windows removes the directory.
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file }.ToString());
            SqliteConnection.ClearPool(connection);
            directory.Delete(recursive: true);
        }
    }
}
