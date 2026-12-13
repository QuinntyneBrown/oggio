using Oggio.Application;
using Oggio.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
namespace Oggio.Tests;

public class FamilyHost : WebApplicationFactory<Program>
{
    public FakeHouseholds Store { get; } = new();
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseWebRoot(Path.Combine(AppContext.BaseDirectory, "public")).UseEnvironment("Testing").ConfigureServices(services =>
        {
            var now = new DateTimeOffset(2026, 7, 11, 12, 0, 0, TimeSpan.Zero);
            var feed = new FakeListings(new Listing("Swimming", now.AddHours(3), now.AddHours(4), "Pool", 43.65, -79.38, "https://example.org", 0, 0, 120, ["Swimming"], now));
            services.AddSingleton<TimeProvider>(new Clock(now));
            services.AddSingleton<IListings>(feed);
            services.AddSingleton<ITravel>(feed);
            services.AddSingleton<IHouseholds>(Store);
        });
    public HttpClient Browser() => CreateClient(new() { BaseAddress = new Uri("https://localhost") });
}
