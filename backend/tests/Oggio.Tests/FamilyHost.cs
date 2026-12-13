using Oggio.Application;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
namespace Oggio.Tests;

public class FamilyHost : WebApplicationFactory<Program>
{
    public FakeHouseholds Store { get; } = new();
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseEnvironment("Testing").ConfigureServices(services => services.AddSingleton<IHouseholds>(Store));
    public HttpClient Browser() => CreateClient(new() { BaseAddress = new Uri("https://localhost") });
}
