using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Email;
using Oggio.Api.Share;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

/// <summary>A site with sharing on, one family and a few stored events.</summary>
internal sealed class ShareSite : IAsyncDisposable
{
    public static readonly GooglePerson Maya = new("send-maya", "maya.rossi@example.test");
    public const string Address = "1 Test Street, Ottawa";
    public AccountSite Site { get; }
    public Outbox Mail { get; } = new();
    public HttpClient Browser { get; private set; } = null!;
    public DateTimeOffset Now => Site.Clock.GetUtcNow();

    internal sealed class Outbox : IMailSender
    {
        private readonly List<Mail> sent = [];
        public List<Mail> Sent { get { lock (sent) return [.. sent]; } }
        /// <summary>What the provider answers to an address. Nothing means it takes the email.</summary>
        public Func<Mail, Exception?> Answer { get; set; } = _ => null;
        public Func<Mail, Task>? Before { get; set; }
        public async Task Send(Mail mail, CancellationToken token)
        {
            if (Before != null) await Before(mail);
            if (Answer(mail) is { } problem) throw problem;
            lock (sent) sent.Add(mail);
        }
    }

    public ShareSite(LoggingTests.Capture? log = null, string? sql = null) => Site = new(log: log)
    {
        Sql = sql,
        Settings = new()
        {
            ["Share:Enabled"] = "true", ["Email:Delivery"] = "true", ["Email:PostalAddress"] = Address,
            ["Email:UnsubscribeKey"] = Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray()),
        },
        Configure = all => all.AddSingleton<IMailSender>(Mail),
    };

    public async Task<ShareSite> Start(string name = "Maya")
    {
        Browser = await Family(Maya, name);
        return this;
    }

    public async Task<HttpClient> Family(GooglePerson person, string name)
    {
        var browser = Site.Browser();
        await Site.SignIn(browser, person, "sign-up");
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        foreach (var (key, answer) in new (string, object)[]
        {
            ("about", new { name, home = "partner" }),
            ("partner", new { name = "Luca", age = 38, interests = Array.Empty<string>() }),
        }) (await browser.PutAsJsonAsync("/api/steps/" + key, answer)).EnsureSuccessStatusCode();
        return browser;
    }

    /// <summary>Saturday 19 December, 11:00 to 11:45 in Ottawa.</summary>
    public static Listing Storytime(string title = "Animal tales storytime") => new(title,
        new(2026, 12, 19, 16, 0, 0, TimeSpan.Zero), new(2026, 12, 19, 16, 45, 0, TimeSpan.Zero),
        "Rockcliffe Park branch, Ottawa Public Library", 45.45, -75.68, "https://www.biblioottawalibrary.ca/storytime",
        0, 0, 12, ["Reading"], null);

    public async Task<string> Listed(params Listing[] events)
    {
        await using var scope = Site.Services.CreateAsyncScope();
        var registry = scope.ServiceProvider.GetRequiredService<Registry>();
        var source = registry.Sources.First(s => s.Approved && s.Format == "toronto-drop-in");
        using var index = new PublicCalendarIndex(Site.Clock, registry);
        // A new check is a new revision, so the site reads the events again.
        Site.Clock.Advance(TimeSpan.FromMinutes(1));
        await new FeedStore(scope.ServiceProvider.GetRequiredService<FamilyDb>(), index)
            .Put(new(source.Url.AbsoluteUri, Now, null, null, events), default);
        return events.Length == 0 ? "" : Verification.EventId(events[0]);
    }

    public async Task<Guid> Relative(string member, string email) =>
        await Id(await Browser.PutAsJsonAsync("/api/share/family/" + member, new { email }));

    public async Task<Guid> Person(string name, string email) =>
        await Id(await Browser.PostAsJsonAsync("/api/share/people", new { name, email }));

    private static async Task<Guid> Id(HttpResponseMessage saved)
    {
        using var _ = saved;
        Assert.True(saved.IsSuccessStatusCode, await saved.Content.ReadAsStringAsync());
        return (await saved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    public static object Once(string name, string email) => new { name, email };

    public Task<HttpResponseMessage> Share(string id, Guid[]? contacts = null, object[]? people = null, string? note = null,
        string? key = null, string kind = "event", HttpClient? browser = null) =>
        Post(new { kind, id, contacts = contacts ?? [], people = people ?? [], note }, key ?? Guid.NewGuid().ToString(), browser);

    public Task<HttpResponseMessage> Post(object body, string? key, HttpClient? browser = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/share") { Content = JsonContent.Create(body) };
        if (key != null) request.Headers.Add("Idempotency-Key", key);
        return (browser ?? Browser).SendAsync(request);
    }

    public Task Work() => Site.Services.GetRequiredService<ShareJob>().Run(default);

    public async Task<List<ShareRow>> Rows()
    {
        await using var db = Site.Database();
        return await db.Shares.AsNoTracking().OrderBy(x => x.CreatedTicks).ThenBy(x => x.Position).ToListAsync();
    }

    public async ValueTask DisposeAsync()
    {
        Browser?.Dispose();
        await Site.DisposeAsync();
    }
}
