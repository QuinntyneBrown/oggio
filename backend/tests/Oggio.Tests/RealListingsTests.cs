using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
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
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            await using var host = factory.WithWebHostBuilder(builder => builder
                .UseEnvironment("Development")
                .UseSetting("LocalDatabase", Path.Combine(directory.FullName, "test.db"))
                .UseSetting("Samples", "true"));
            await using var scope = host.Services.CreateAsyncScope();
            var listings = scope.ServiceProvider.GetRequiredService<IListings>();
            Assert.IsType<FeedStore>(listings);
            Assert.Empty(await listings.Read(CancellationToken.None));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
