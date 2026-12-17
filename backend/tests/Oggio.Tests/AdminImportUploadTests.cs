// Acceptance Test
// Traces to: L2-265, L2-267, L2-268, L2-282
// Description: Upload an event file in bounded parts, check it on the server and cancel without writing anything.
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Admin;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Site = Oggio.Tests.AdminApiTests.Site;

namespace Oggio.Tests;

public class AdminImportUploadTests
{
    // L2-303, L2-304
    [Fact]
    public async Task OnlyConfirmedLiveDetailsPopulateAnExistingEvent()
    {
        await using var site = new Site();
        using var owner = site.Browser();
        await site.SignIn(owner, AdminApiTests.Owner);
        var events = await owner.GetFromJsonAsync<Oggio.Api.EventList>("/api/admin/events");
        var id = events!.Events.Single(x => x.Title == "Swimming").Id;
        var path = $"/api/admin/events/{id}/details";
        var file = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new[] { new { eventId = id, details = new { summary = "Bring towels" } } });
        var draft = await Upload(owner, file);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsync($"{Root}/{draft.Id}/details", null)).StatusCode);
        var live = await Upload(owner, file, destination: "live");
        var original = await owner.GetStringAsync(path);
        Assert.DoesNotContain("Bring towels", original);
        (await owner.PostAsync($"{Root}/{live.Id}/details", null)).EnsureSuccessStatusCode();
        Assert.Contains("Bring towels", await owner.GetStringAsync(path));
        using var stale = await owner.PutAsync(path, new StringContent(original, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
    }

    private const string Root = "/api/admin/jobs/imports";
    private const int Part = 16 * 1024;

    private sealed record Run(string Id, string Status, int Received, int? Rows, string? Note);

    private static object Reservation(int length, string name = "events.json", string destination = "drafts",
        Guid? request = null) =>
        new { requestId = request ?? Guid.NewGuid(), fileName = name, length, destination };

    private static async Task<Run> Read(Task<HttpResponseMessage> call)
    {
        using var response = await call;
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Run>())!;
    }

    private static Task<HttpResponseMessage> Put(HttpClient client, string id, int start, byte[] bytes) =>
        client.PutAsync($"{Root}/{id}/parts/{start}", new ByteArrayContent(bytes));

    private static async Task<Run> Upload(HttpClient client, byte[] file, int size = Part, string destination = "drafts")
    {
        var run = await Read(client.PostAsJsonAsync(Root, Reservation(file.Length, destination: destination)));
        for (var at = 0; at < file.Length; at += size)
            await Read(Put(client, run.Id, at, file[at..Math.Min(at + size, file.Length)]));
        return await Read(client.PostAsync($"{Root}/{run.Id}/check", null));
    }

    private static byte[] Events(int count) =>
        Encoding.UTF8.GetBytes("{\"events\":[" + string.Join(',', Enumerable.Repeat("{}", count)) + "]}");

    [Fact]
    public async Task OnlyAdmittedStaffReserveAndOnlyOwnersChooseLive()
    {
        await using var site = new Site();
        using var visitor = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await visitor.PostAsJsonAsync(Root, Reservation(2))).StatusCode);

        using var owner = site.Browser();
        await site.SignIn(owner, AdminApiTests.Owner);
        await owner.PostAsJsonAsync("/api/admin/admins", new { email = "editor@example.org", role = "Editor" });
        using var editor = site.Browser();
        await site.SignIn(editor, "editor@example.org");
        Assert.Equal(HttpStatusCode.Forbidden,
            (await editor.PostAsJsonAsync(Root, Reservation(2, destination: "live"))).StatusCode);
        var mine = await Read(owner.PostAsJsonAsync(Root, Reservation(2, destination: "live")));
        // Another person's attempt looks like none at all.
        Assert.Equal(HttpStatusCode.NotFound, (await Put(editor, mine.Id, 0, "[]"u8.ToArray())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await editor.PostAsync($"{Root}/{mine.Id}/cancel", null)).StatusCode);
        owner.DefaultRequestHeaders.Remove("X-Oggio-Admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsJsonAsync(Root, Reservation(2))).StatusCode);
    }

    [Fact]
    public async Task ReservationsAndPartsRepeatSafely()
    {
        await using var site = new Site();
        using var owner = site.Browser();
        await site.SignIn(owner, AdminApiTests.Owner);
        var request = Guid.NewGuid();
        var first = await Read(owner.PostAsJsonAsync(Root, Reservation(4, request: request)));
        Assert.Equal(first.Id, (await Read(owner.PostAsJsonAsync(Root, Reservation(4, request: request)))).Id);
        Assert.Equal(HttpStatusCode.Conflict,
            (await owner.PostAsJsonAsync(Root, Reservation(5, request: request))).StatusCode);

        await Read(Put(owner, first.Id, 0, "[{"u8.ToArray()));
        Assert.Equal(2, (await Read(Put(owner, first.Id, 0, "[{"u8.ToArray()))).Received);
        Assert.Equal(HttpStatusCode.Conflict, (await Put(owner, first.Id, 0, "{}"u8.ToArray())).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Put(owner, first.Id, 3, "]"u8.ToArray())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Put(owner, first.Id, 2, "}]]"u8.ToArray())).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync($"{Root}/{first.Id}/check", null)).StatusCode);
    }

    // L2-267: no name, size or content turns a file away.
    [Fact]
    public async Task EveryFileIsAcceptedAndReadAsFarAsItCanBe()
    {
        await using var site = new Site();
        using var owner = site.Browser();
        await site.SignIn(owner, AdminApiTests.Owner);
        await Read(owner.PostAsJsonAsync(Root, Reservation(ImportFile.ReadLimit + 1, "huge.csv")));
        await Read(owner.PostAsJsonAsync(Root, Reservation(2, new string('a', 300) + ".json")));

        var utf16 = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes("[{},{}]")).ToArray();
        foreach (var (file, rows) in new (byte[], int?)[]
        {
            (Events(5001), 5001), (Events(0), 0), ("{}"u8.ToArray(), 1), ("[{},{},] // two"u8.ToArray(), 2),
            (utf16, 2), ("title,start"u8.ToArray(), null), (new byte[] { 0x5B, 0xFF, 0x5D }, null),
            (Array.Empty<byte>(), null)
        })
        {
            var accepted = await Upload(owner, file);
            Assert.Equal(("Checked", rows), (accepted.Status, accepted.Rows));
            Assert.Equal(rows == null ? ImportFile.Unread : null, accepted.Note);
        }
    }

    // L2-282.3: an uploaded file waits for a person to import it, whichever destination was chosen.
    [Theory]
    [InlineData("drafts")]
    [InlineData("live")]
    public async Task AnUploadNobodyImportedIsNotAmongTheEventsAnyoneCanFind(string destination)
    {
        const string feed = "https://library.example.org/feed";
        await using var site = new Site(extend: b => b.ConfigureServices(services =>
        {
            services.AddSingleton(new Registry([new("Toronto", "ical", new(feed), "America/Toronto", true, "https://example.org/terms", [])]));
            services.AddScoped<IListings, FeedStore>();
        }));
        var now = site.Clock.GetUtcNow();
        await using (var scope = site.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<IFeedStore>().Put(new(feed, now, null, null, [new("Public skate",
                now.AddDays(1), now.AddDays(1).AddHours(1), "Rink", 43.65, -79.38, "https://example.org/skate", 0, 0, 120, [], null)]), default);
        using var owner = site.Browser();
        await site.SignIn(owner, AdminApiTests.Owner);
        var file = $$"""[{"title":"Unannounced party","start":"{{now.AddDays(1):O}}","venue":"Rink","area":"Toronto","latitude":43.65,"longitude":-79.38}]""";
        Assert.Equal("Checked", (await Upload(owner, Encoding.UTF8.GetBytes(file), destination: destination)).Status);

        using var visitor = site.CreateClient();
        var found = await visitor.GetStringAsync("/api/events?area=greater-toronto");
        Assert.Contains("Public skate", found);
        Assert.DoesNotContain("Unannounced party", found);
        // The public addresses belong to the family site.
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync("/api/events/areas")).StatusCode);
    }

    [Fact]
    public async Task CancellingDiscardsTheFileAndWritesNoEvent()
    {
        await using var site = new Site();
        using var owner = site.Browser();
        await site.SignIn(owner, AdminApiTests.Owner);
        var before = await owner.GetStringAsync("/api/admin/events");
        var run = await Read(owner.PostAsJsonAsync(Root, Reservation(4)));
        await Read(Put(owner, run.Id, 0, "[{"u8.ToArray()));

        Assert.Equal("Cancelled", (await Read(owner.PostAsync($"{Root}/{run.Id}/cancel", null))).Status);
        Assert.Equal(HttpStatusCode.Conflict, (await Put(owner, run.Id, 2, "}]"u8.ToArray())).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync($"{Root}/{run.Id}/check", null)).StatusCode);
        await using var scope = site.Services.CreateAsyncScope();
        Assert.Empty(scope.ServiceProvider.GetRequiredService<FamilyDb>().ImportParts);
        Assert.Equal(before, await owner.GetStringAsync("/api/admin/events"));
    }
}
