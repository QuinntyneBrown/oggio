using Microsoft.AspNetCore.Mvc.Testing;
namespace Oggio.Tests;

public class HealthTests
{
    [Fact]
    public async Task HostIsReady()
    {
        await using var factory = new FamilyHost();
        using var client = factory.CreateClient();
        Assert.Equal("Healthy", await client.GetStringAsync("/health"));
    }
}
