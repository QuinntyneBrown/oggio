using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Oggio.Infrastructure;
using OpenTelemetry.Trace;
namespace Oggio.Tests;

/// <summary>
/// The family site with a real database and optional accounts switched on. Only Google's answers
/// are fixtures: the state, the cookies, the PKCE exchange and the ID token checks are the real ones.
/// </summary>
public sealed class AccountSite : WebApplicationFactory<Program>
{
    public const string ClientId = "oggio-client";
    public const string Origin = "https://localhost";
    private readonly string path = Path.Combine(Path.GetTempPath(), $"oggio-account-{Guid.NewGuid():N}.db");
    private readonly string environment;
    private readonly bool configured;
    private readonly LoggingTests.Capture? log;
    public Clock Clock { get; } = new(new DateTimeOffset(2026, 12, 18, 14, 0, 0, TimeSpan.Zero));
    public GoogleFake Google { get; }
    public string WebRoot { get; init; } = Path.Combine(AppContext.BaseDirectory, "public");

    /// <summary>Further configuration, such as email delivery, read when the host starts.</summary>
    public Dictionary<string, string> Settings { get; init; } = [];

    /// <summary>Further services, such as a stand-in mail provider.</summary>
    public Action<IServiceCollection>? Configure { get; init; }

    /// <param name="log">Receives every record the site's own code writes, for a test that reads the log.</param>
    public AccountSite(bool configured = true, string environment = "Testing", LoggingTests.Capture? log = null)
    {
        this.configured = configured;
        this.environment = environment;
        this.log = log;
        Google = new(Clock);
        TestDatabase.Create(path);
    }

    public FamilyDb Database() => new(new DbContextOptionsBuilder<FamilyDb>()
        .UseSqlite(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()).AddInterceptors(TestDatabase.NoDiskSync).Options);

    // SQLite can keep a writer open on Windows. Include committed pages still in the WAL.
    public async Task<byte[]> StoredBytes()
    {
        using var bytes = new MemoryStream();
        async Task Append(string file)
        {
            var start = bytes.Position;
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    await stream.CopyToAsync(bytes);
                    return;
                }
                catch (IOException error) when (error is not FileNotFoundException && attempt < 100)
                {
                    // SQLite locks the file for a moment while it commits or checkpoints.
                    bytes.SetLength(start);
                    await Task.Delay(20);
                }
            }
        }
        await Append(path);
        try { await Append(path + "-wal"); }
        catch (FileNotFoundException) { /* SQLite already checkpointed and removed the log. */ }
        return bytes.ToArray();
    }

    /// <summary>A SQL Server database to use in place of the local file, as in production.</summary>
    public string? Sql { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        foreach (var (key, value) in Settings) builder.UseSetting(key, value);
        builder.UseEnvironment(environment).UseWebRoot(WebRoot)
            .UseSetting("Accounts:Google:ClientId", configured ? ClientId : "")
            .UseSetting("Accounts:Google:ClientSecret", configured ? "test-secret" : "")
            .UseSetting("ConnectionStrings:Sql", Sql ?? "").UseSetting("LocalDatabase", path)
            .ConfigureServices(services =>
            {
                if (Sql == null) services.AddFastTestDatabase();
                services.AddSingleton<TimeProvider>(Clock);
                Configure?.Invoke(services);
                services.AddHttpClient("google-sign-in").ConfigurePrimaryHttpMessageHandler(() => Google);
                if (log != null)
                {
                    services.AddSingleton<ILoggerProvider>(new LoggingTests.CaptureProvider(log));
                    // Collect the same HTTP attributes as the deployed app, with no exporter.
                    services.AddOpenTelemetry().WithTracing(tracing => tracing.AddAspNetCoreInstrumentation());
                }
            });
    }

    /// <summary>A browser with its own cookies. It never follows a redirect, so each step can be read.</summary>
    public HttpClient Browser(string origin = Origin, string? agent = null)
    {
        var client = CreateClient(new() { BaseAddress = new Uri(origin), AllowAutoRedirect = false });
        if (agent != null) client.DefaultRequestHeaders.UserAgent.ParseAdd(agent);
        return client;
    }

    public static async Task<string> PendingVersion(HttpClient browser)
    {
        var state = await browser.GetFromJsonAsync<JsonElement>("/api/auth/state");
        var version = state.GetProperty("pendingVersion").GetString()!;
        Assert.Matches("^[0-9A-F]{64}$", version);
        return version;
    }

    /// <summary>Starts an attempt and returns the query Oggio sent the browser to Google with.</summary>
    public static async Task<Dictionary<string, string>> Start(HttpClient browser, string mode = "sign-in", string? returnTo = null,
        bool another = false)
    {
        var pendingVersion = another ? await PendingVersion(browser) : null;
        using var response = await browser.PostAsJsonAsync("/api/auth/google/start", new { mode, returnTo, another, pendingVersion });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var url = new Uri((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!);
        Assert.Equal("https://accounts.google.com/o/oauth2/v2/auth", url.GetLeftPart(UriPartial.Path));
        return QueryHelpers.ParseQuery(url.Query).ToDictionary(pair => pair.Key, pair => pair.Value.ToString());
    }

    /// <summary>Complete one trip with a new authorization code, preserving the response cookies.</summary>
    public async Task<HttpResponseMessage> Return(HttpClient browser, GooglePerson person, string mode = "sign-in", string? returnTo = null)
    {
        var sent = await Start(browser, mode, returnTo);
        Google.Answer(person, sent["nonce"]);
        return await browser.GetAsync($"/auth/google/callback?code=fixture-{Google.Calls}&state={sent["state"]}");
    }

    /// <summary>One whole round trip as this person. Returns where Oggio sends the browser afterwards.</summary>
    public async Task<string> SignIn(HttpClient browser, GooglePerson person, string mode = "sign-in", string? returnTo = null)
    {
        using var response = await Return(browser, person, mode, returnTo);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response.Headers.Location!.OriginalString;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        SqliteConnection.ClearAllPools();
        foreach (var file in new[] { path, path + "-wal", path + "-shm" })
            try { File.Delete(file); } catch (IOException) { /* a temp file the OS will clear */ }
    }
}

public sealed record GooglePerson(string Subject, string Email, string Name = "Maya Rossi", bool Verified = true,
    string? Picture = "https://lh3.googleusercontent.com/a/photo=s96-c");

/// <summary>Stands in for Google's token and key endpoints, and signs ID tokens with its own key.</summary>
public sealed class GoogleFake(Clock clock) : HttpMessageHandler
{
    private readonly RsaSecurityKey key = new(RSA.Create(2048)) { KeyId = "test-key" };
    private GooglePerson? person;
    private string? nonce;
    /// <summary>Every form Oggio posted to the token endpoint.</summary>
    public List<Dictionary<string, string>> Exchanges { get; } = [];
    public int Calls { get; private set; }
    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
    public string Issuer { get; set; } = "https://accounts.google.com";
    public string Audience { get; set; } = AccountSite.ClientId;
    /// <summary>How long ago Google issued the token. Each one is good for an hour.</summary>
    public TimeSpan Age { get; set; } = TimeSpan.Zero;
    /// <summary>Signs with a key Google never published.</summary>
    public bool Forged { get; set; }
    /// <summary>Never answers, as an unreachable Google would.</summary>
    public bool Silent { get; set; }
    public bool SilentKeys { get; set; }
    public string? TokenResponse { get; set; }
    public string? KeyResponse { get; set; }
    public string? LastIdToken { get; private set; }
    // The browser fixture supplies its own fictional provider. HTTP tests use Answer directly.
    public Func<string, (GooglePerson Person, string Nonce)>? BrowserAnswer { get; set; }

    public void Answer(GooglePerson who, string forNonce) => (person, nonce) = (who, forNonce);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Calls++;
        if (Silent) await Task.Delay(Timeout.Infinite, token);
        if (request.Method == HttpMethod.Get)
        {
            if (SilentKeys) await Task.Delay(Timeout.Infinite, token);
            if (KeyResponse != null) return Raw(KeyResponse);
            var published = JsonWebKeyConverter.ConvertFromRSASecurityKey(key);
            return Json(new { keys = new[] { new { kty = published.Kty, kid = published.Kid, n = published.N, e = published.E, alg = "RS256", use = "sig" } } });
        }
        var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(token));
        var spent = Exchanges.Any(previous => previous["code"] == form["code"]);
        Exchanges.Add(form.ToDictionary(pair => pair.Key, pair => pair.Value.ToString()));
        if (spent) return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { error = "invalid_grant" }) };
        if (TokenResponse != null) return Raw(TokenResponse);
        if (BrowserAnswer != null) (person, nonce) = BrowserAnswer(form["code"].ToString());
        if (Status != HttpStatusCode.OK || person == null) return new HttpResponseMessage(Status == HttpStatusCode.OK ? HttpStatusCode.BadRequest : Status);
        var now = clock.GetUtcNow().UtcDateTime - Age;
        var claims = new Dictionary<string, object>
        {
            ["sub"] = person.Subject, ["email"] = person.Email, ["email_verified"] = person.Verified,
            ["name"] = person.Name, ["nonce"] = nonce!,
        };
        if (person.Picture != null) claims["picture"] = person.Picture;
        var signer = Forged ? new RsaSecurityKey(RSA.Create(2048)) { KeyId = "test-key" } : key;
        var identity = new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer, Audience = Audience, Claims = claims, IssuedAt = now, NotBefore = now, Expires = now.AddHours(1),
            SigningCredentials = new SigningCredentials(signer, SecurityAlgorithms.RsaSha256),
        });
        LastIdToken = identity;
        return Json(new { id_token = identity, access_token = "access-token-oggio-must-drop", refresh_token = "refresh-token-oggio-must-drop", token_type = "Bearer", expires_in = 3600 });
    }

    private static HttpResponseMessage Json(object body) => Raw(JsonSerializer.Serialize(body));

    private static HttpResponseMessage Raw(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
