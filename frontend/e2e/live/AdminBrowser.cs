#:project ../../../backend/tests/Oggio.Tests/Oggio.Tests.csproj
#:property PublishAot=false

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Oggio.Tests;

// Share the isolated SQLite database, listings and Google responder with the HTTP tests.
// Kestrel listens only on loopback. Playwright supplies the two Angular builds.
Environment.SetEnvironmentVariable("ASPNETCORE_TEST_CONTENTROOT_OGGIO_API",
    Path.GetFullPath("../backend/src/Oggio.Api"));
await using var site = new AdminApiTests.Site();
site.GoogleAccount("owner@example.org");
site.UseKestrel(4785);
site.StartServer();
var lifetime = site.Services.GetRequiredService<IHostApplicationLifetime>();
await Task.Delay(Timeout.Infinite, lifetime.ApplicationStopping)
    .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
