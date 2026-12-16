// Acceptance Test
// Traces to: L2-096, L2-101, L2-103, L2-105, L2-171, L2-188, L2-213
// Description: Verify the SQL grants, database-independent health, opt-in telemetry and hosting guards against the checked-in files and the local API.
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using OpenTelemetry.Trace;
namespace Oggio.Tests;

public class OperationsChecksTests
{
    static string Repo()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Dockerfile"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
    static string Read(string path) => File.ReadAllText(Path.Combine(Repo(), path));

    // L2-096: the grants a user holds on a table, read from infra/permissions.sql.
    static HashSet<string> Grants(string user, string table) =>
        Regex.Matches(Read("infra/permissions.sql"), @"GRANT\s+([A-Z, ]+?)\s+ON\s+dbo\.(\w+)\s+TO\s+\[([\w-]+)\]")
            .Where(m => m.Groups[2].Value == table && m.Groups[3].Value == user)
            .SelectMany(m => m.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries))
            .ToHashSet();

    [Fact]
    public void WebIdentityHasCrudOnFamiliesAndSelectOnFeeds()
    {
        Assert.Equal(["DELETE", "INSERT", "SELECT", "UPDATE"], Grants("oggio-api", "Families").Order());
        Assert.Equal(["SELECT"], Grants("oggio-api", "Feeds"));
    }

    [Fact]
    public void OnlyTheApiCanMaintainBrowserPushSubscriptions()
    {
        Assert.Equal(["DELETE", "INSERT", "SELECT", "UPDATE"], Grants("oggio-api", "PushSubscriptions").Order());
        Assert.Empty(Grants("oggio-job", "PushSubscriptions"));
    }

    [Fact]
    public void OnlyTheApiCanReadAndReserveTheExistingMailSlots()
    {
        Assert.Equal(["SELECT", "UPDATE"], Grants("oggio-api", "MailSlots").Order());
        Assert.Empty(Grants("oggio-job", "MailSlots"));
    }

    [Fact]
    public void DiscoveryWritesScoresWithoutDeleteOrHouseholdAccess()
    {
        Assert.Equal(["INSERT", "SELECT", "UPDATE"], Grants("oggio-job", "EventScores").Order());
        Assert.Empty(Grants("oggio-job", "Families"));
        Assert.Equal(["SELECT"], Grants("oggio-api", "EventScores"));
    }

    [Fact]
    public void JobIdentityCanWriteFeedsAndNeverTouchesFamilies()
    {
        Assert.Equal(["INSERT", "SELECT", "UPDATE"], Grants("oggio-job", "Feeds").Order());
        Assert.Empty(Grants("oggio-job", "Families"));
        Assert.DoesNotContain("oggio-job", Regex.Matches(Read("infra/permissions.sql"), @"ADD MEMBER \[([\w-]+)\]").Select(m => m.Groups[1].Value));
    }

    [Fact]
    public async Task HealthReturnsHealthyWithoutAnyDatabaseCheck()
    {
        await using var factory = new FamilyHost();
        var registrations = factory.Services.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;
        Assert.Empty(registrations);
        using var response = await factory.CreateClient().GetAsync("/health");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task NoExporterIsRegisteredWithoutAConnectionString()
    {
        await using var factory = new FamilyHost();
        _ = factory.CreateClient();
        Assert.Null(factory.Services.GetService<TracerProvider>());
    }

    [Fact]
    public async Task TelemetryIsRegisteredWhenTheConnectionStringIsSet()
    {
        // Set it for this host alone. An environment variable reaches every host that another test starts
        // meanwhile, and each then waits on an endpoint that never answers.
        // An unroutable local endpoint with a dummy key: nothing leaves the machine and no credential is used.
        await using var factory = new FamilyHost().WithWebHostBuilder(builder => builder.UseSetting(
            "APPLICATIONINSIGHTS_CONNECTION_STRING",
            "InstrumentationKey=00000000-0000-0000-0000-000000000000;IngestionEndpoint=http://127.0.0.1:9/"));
        _ = factory.CreateClient();
        Assert.NotNull(factory.Services.GetService<TracerProvider>());
    }

    [Fact]
    public void ImageRunsAsNonRootOnPort8080AndIngressRejectsPlainHttp()
    {
        var docker = Read("Dockerfile");
        Assert.Matches(@"(?m)^USER \$APP_UID\s*$", docker);
        Assert.Matches(@"(?m)^EXPOSE 8080\s*$", docker);
        var bicep = Read("infra/platform.bicep");
        Assert.Contains("targetPort: 8080", bicep);
        Assert.Contains("allowInsecure: false", bicep);
    }

    [Fact]
    public void DatabaseIsAlwaysOnS0WithFourteenDaysOfRecoveryAndABudgetAlert()
    {
        var bicep = Read("infra/platform.bicep");
        Assert.Matches(@"sku: \{\s*name: 'S0'\s*tier: 'Standard'\s*\}", bicep);
        Assert.Matches(@"retentionDays: 14\b", bicep);
        Assert.Contains("Microsoft.Consumption/budgets", bicep);
        Assert.Contains("contactRoles: ['Owner']", bicep);
        Assert.DoesNotContain("autoPauseDelay", bicep);
        Assert.DoesNotContain("freeLimit", bicep, StringComparison.OrdinalIgnoreCase);
    }
}
