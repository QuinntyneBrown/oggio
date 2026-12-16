// Acceptance Test
// Traces to: L2-067, L2-068, L2-069
// Description: Verify the browser household secret cookie and its hashed row, cookie replay, and that a second concurrent save returns 409 and keeps the first write.
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Oggio.Application;
using Oggio.Domain;
using Oggio.Infrastructure;
namespace Oggio.Tests;

public sealed class SessionSecretTests : IAsyncLifetime
{
    private readonly string file = Path.Combine(Path.GetTempPath(), $"oggio-session-{Guid.NewGuid():N}.db");
    private WebApplicationFactory<Program> host = null!;

    private FamilyDb Database() => new(new DbContextOptionsBuilder<FamilyDb>().UseSqlite($"Data Source={file};Pooling=False").Options);

    public async Task InitializeAsync()
    {
        TestDatabase.Create(file);
        host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Testing")
            .UseWebRoot(Path.Combine(AppContext.BaseDirectory, "public")).UseSetting("LocalDatabase", file)
            .ConfigureServices(services => services.AddFastTestDatabase()));
    }

    public async Task DisposeAsync()
    {
        await host.DisposeAsync();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var path in new[] { file, file + "-wal", file + "-shm" })
            try { File.Delete(path); } catch (IOException) { /* a temp file the OS will clear */ }
    }

    private HttpClient Browser() => host.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });

    private static string Cookie(HttpResponseMessage response) =>
        Assert.Single(response.Headers.GetValues("Set-Cookie"));

    [Fact]
    public async Task ANewHouseholdGetsA64CharacterHttpOnlySecureLaxYearLongCookie()
    {
        using var response = await Browser().PostAsync("/api/household", null);
        var cookie = Cookie(response);
        Assert.Matches(@"^__Host-oggio=[0-9A-Fa-f]{64};", cookie);
        var attributes = cookie.Split(';').Skip(1).Select(a => a.Trim().ToLowerInvariant()).ToArray();
        Assert.Contains("httponly", attributes);
        Assert.Contains("secure", attributes);
        Assert.Contains("samesite=lax", attributes);
        Assert.Contains("path=/", attributes);
        Assert.Contains("max-age=31536000", attributes);
    }

    [Fact]
    public async Task EachHouseholdGetsADifferentSecret()
    {
        using var first = await Browser().PostAsync("/api/household", null);
        using var second = await Browser().PostAsync("/api/household", null);
        Assert.NotEqual(Cookie(first).Split(';')[0], Cookie(second).Split(';')[0]);
    }

    [Fact]
    public async Task TheRowIdIsTheUppercaseSha256OfTheTokenAndTheTokenIsNotStored()
    {
        using var response = await Browser().PostAsync("/api/household", null);
        var token = Cookie(response).Split(';')[0].Split('=')[1];
        var expected = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        Assert.Equal(expected.ToUpperInvariant(), expected);
        await using var db = Database();
        var row = await db.Families.AsNoTracking().SingleAsync();
        Assert.Equal(expected, row.Id);
        Assert.DoesNotContain(token, row.Id + row.Data, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(63)]
    [InlineData(65)]
    public async Task ACookieThatIsNot64CharactersIsIgnored(int length)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/household");
        request.Headers.Add("Cookie", "__Host-oggio=" + new string('a', length));
        using var response = await Browser().SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ReplayingTheCookieOpensTheSameHouseholdWithoutANewCookie()
    {
        using var created = await Browser().PostAsync("/api/household", null);
        var cookie = Cookie(created).Split(';')[0];
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/household");
        request.Headers.Add("Cookie", cookie);
        using var replay = await Browser().SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.False(replay.Headers.Contains("Set-Cookie"));
        await using var db = Database();
        Assert.Equal(1, await db.Families.CountAsync());
    }

    [Fact]
    public async Task TheSecondOfTwoConcurrentSavesConflictsAndTheFirstWriteIsKept()
    {
        using var created = await Browser().PostAsync("/api/household", null);
        var id = BrowserSessionId(Cookie(created));
        await using var tabOne = Database();
        await using var tabTwo = Database();
        var one = new Households(tabOne);
        var two = new Households(tabTwo);
        var first = await one.Find(id, default) ?? throw new InvalidOperationException();
        var second = await two.Find(id, default) ?? throw new InvalidOperationException();
        await one.Save(id, first with { Answers = new(first.Answers) { ["name"] = ["Maya"] } }, default);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() =>
            two.Save(id, second with { Answers = new(second.Answers) { ["name"] = ["Other"] } }, default));
        await using var check = Database();
        var saved = await new Households(check).Find(id, default);
        Assert.Equal(["Maya"], saved!.Answers["name"]);
    }

    [Fact]
    public async Task AConflictingWriteReturns409OverHttp()
    {
        await using var conflicting = host.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHouseholds>();
            services.AddScoped<IHouseholds, ConflictOnSave>();
        }));
        using var created = await Browser().PostAsync("/api/household", null);
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/steps/about")
        { Content = JsonContent.Create(new { name = "Maya", home = "solo" }) };
        request.Headers.Add("Cookie", Cookie(created).Split(';')[0]);
        using var client = conflicting.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private static string BrowserSessionId(string cookie) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(cookie.Split(';')[0].Split('=')[1])));

    private sealed class ConflictOnSave(FamilyDb db) : IHouseholds
    {
        private readonly Households inner = new(db);
        public Task<Household?> Find(string id, CancellationToken token) => inner.Find(id, token);
        public Task Save(string id, Household household, CancellationToken token) => throw new DbUpdateConcurrencyException();
        public Task<bool> Delete(string id, CancellationToken token) => inner.Delete(id, token);
    }
}
