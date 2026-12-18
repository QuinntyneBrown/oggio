// Acceptance Test
// Traces to: L2-096, L2-101, L2-103, L2-105, L2-171, L2-188, L2-213, L2-291, L2-318
// Description: Verify the SQL grants, database-independent health, opt-in telemetry and hosting guards against the checked-in files and the local API.
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Oggio.Infrastructure;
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

    // L2-318: only discovery deletes a vector. The API may add one for an event that has none.
    [Fact]
    public void DiscoveryMaintainsEventVectorsAndTheApiOnlyAddsThem()
    {
        Assert.Equal(["DELETE", "INSERT", "SELECT", "UPDATE"], Grants("oggio-job", "EventEmbeddings").Order());
        Assert.Equal(["INSERT", "SELECT", "UPDATE"], Grants("oggio-api", "EventEmbeddings").Order());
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
    public void OnlyTheApiCanKeepShareContactsAndSendShares()
    {
        Assert.Equal(["DELETE", "INSERT", "SELECT", "UPDATE"], Grants("oggio-api", "ShareContacts").Order());
        Assert.Equal(["DELETE", "INSERT", "SELECT", "UPDATE"], Grants("oggio-api", "Shares").Order());
        Assert.Equal(["DELETE", "INSERT", "SELECT"], Grants("oggio-api", "ShareStops").Order());
        foreach (var table in new[] { "ShareContacts", "Shares", "ShareStops" })
            Assert.Empty(Grants("oggio-job", table));
    }

    // L2-340: the discovery job has no reason to see a subscriber's address.
    [Fact]
    public void OnlyTheApiCanKeepCollectionSubscribers()
    {
        foreach (var table in new[] { "CollectionSubscriptions", "CollectionSends", "CollectionMembers", "CollectionMailings" })
        {
            Assert.Equal(["DELETE", "INSERT", "SELECT", "UPDATE"], Grants("oggio-api", table).Order());
            Assert.Empty(Grants("oggio-job", table));
        }
    }

    // A table without a grant passes every local test and fails only in production.
    [Fact]
    public void EveryTableTheApplicationKeepsHasAGrant()
    {
        using var factory = new FamilyHost();
        using var scope = factory.Services.CreateScope();
        var tables = scope.ServiceProvider.GetRequiredService<FamilyDb>().Model.GetEntityTypes()
            .Select(x => x.GetTableName()!).Distinct();
        string[] missing = [.. tables.Where(x => Grants("oggio-api", x).Count == 0 && Grants("oggio-job", x).Count == 0)];
        Assert.Equal([], missing);
    }

    [Fact]
    public async Task TheGrantsReachTheShareTablesAndTheCheckNamesATableWithoutOne()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 }) return;
        await using var database = await TestSqlServer.Create();
        // Azure creates these users from the managed identities. Here the same names need no login.
        foreach (var user in new[] { "oggio-api", "oggio-job", "oggio-migrate" })
            await database.Execute($"CREATE USER [{user}] WITHOUT LOGIN");
        await database.Execute("CREATE TABLE dbo.Forgotten(Id int)");
        var grants = Regex.Replace(Read("infra/permissions.sql"), @"\$\(\w+\)", Guid.Empty.ToString());
        await database.Execute(grants);

        await database.Execute("EXECUTE AS USER = 'oggio-api'; SELECT TOP 1 * FROM dbo.ShareContacts; DELETE FROM dbo.Shares;" +
            "DELETE FROM dbo.ShareStops; DELETE FROM dbo.CollectionSubscriptions; DELETE FROM dbo.CollectionSends; DELETE FROM dbo.CollectionMembers; DELETE FROM dbo.CollectionMailings; REVERT");
        foreach (var table in new[] { "ShareContacts", "Shares", "ShareStops", "CollectionSubscriptions", "CollectionSends", "CollectionMembers", "CollectionMailings" })
        {
            var refused = await Assert.ThrowsAsync<SqlException>(() =>
                database.Execute($"EXECUTE AS USER = 'oggio-job'; SELECT * FROM dbo.{table}"));
            Assert.Equal(229, refused.Number);
            await database.Execute("IF USER_NAME() <> 'dbo' REVERT");
        }

        await using var db = database.Db();
        // Two people outside the household share an account. SQL Server would count their empty slots as a duplicate.
        var account = new AccountRow { Id = Guid.NewGuid(), Subject = "s", Email = "maya@example.com", Name = "Maya" };
        db.Accounts.Add(account);
        foreach (var name in new[] { "Nonna Rosa", "Priya" })
            db.ShareContacts.Add(new() { Id = Guid.NewGuid(), AccountId = account.Id, Name = name, Email = "one@example.com" });
        await db.SaveChangesAsync();

        var found = await db.Database.SqlQueryRaw<string>(Read("infra/tables-without-grants.sql")).ToListAsync();
        Assert.Equal(["Forgotten"], found);
    }

    // L2-191, L2-193, L2-291.9, L2-366.1: running setup again must not switch a configured feature off.
    [Theory]
    [InlineData("Admin"), InlineData("Accounts"), InlineData("Email"), InlineData("Export"), InlineData("Images"), InlineData("Push"), InlineData("Share")]
    public void AFullSetupKeepsTheSettingsOfEveryFeature(string section)
    {
        var setup = Read("infra/setup.ps1");
        var pattern = Regex.Match(setup, @"\$_\.name -match '([^']+)'").Groups[1].Value;
        Assert.Matches(pattern, section + "__Enabled");
        Assert.DoesNotMatch(pattern, "OGGIO_COMMIT");
    }

    [Theory]
    [InlineData("Email__Smtp__Password"), InlineData("Email__UnsubscribeKey"), InlineData("Push__PrivateKey"), InlineData("Images__Gemini__ApiKey")]
    public void AFullSetupRefusesASecretStoredInPlainText(string setting) =>
        Assert.Contains($"'{setting}'", Regex.Match(Read("infra/setup.ps1"), @"\$setting\.name -in ([^\n]+?) -and !\$setting\.secretRef").Groups[1].Value);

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
