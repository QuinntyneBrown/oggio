// Acceptance Test
// Traces to: L2-330, L2-341
// Description: An admin sets when a collection goes live, in Toronto time. A job publishes it then with nobody signed in, and the schedule can be cancelled.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application.Collections;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class AdminCollectionScheduleTests : IAsyncLifetime
{
    private const string Path = "/api/admin/collections";
    private const string Page = "https://oggio.ca/api/collections/little-ones";
    private static readonly Guid Photo = Guid.NewGuid();

    // The site's clock starts on Friday 18 December 2026, 4:30 PM in Toronto.
    private readonly AdminApiTests.Site site = new(extend: builder => builder.UseSetting("Collections:Enabled", "true"));
    private HttpClient admin = null!;
    private HttpClient visitor = null!;
    private Guid collection;

    public async Task InitializeAsync()
    {
        admin = site.Browser();
        visitor = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        collection = (await (await admin.PostAsJsonAsync(Path, new { name = "Little Ones" })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        await using var scope = site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        db.AdminPhotos.Add(new() { Id = Photo, Bytes = [1], ContentType = "image/jpeg" });
        var row = db.AdminDocuments.Single(doc => doc.Id == "collections");
        var book = JsonSerializer.Deserialize<CollectionBook>(row.Data)!;
        book.Uploads[Photo.ToString("N")] = site.Clock.GetUtcNow();
        row.Data = JsonSerializer.Serialize(book);
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        visitor.Dispose();
        await site.DisposeAsync();
    }

    private static Dictionary<string, object?> Body(int version, string? goesLiveAt = null, string tagline = "Small outings")
    {
        var body = new Dictionary<string, object?>
        {
            ["version"] = version, ["name"] = "Little Ones", ["tagline"] = tagline, ["intro"] = "", ["slug"] = "little-ones",
            ["hero"] = new HeroImage(Photo.ToString("N"), "Children by a fire", "middle"), ["eventIds"] = Array.Empty<string>(),
            ["sections"] = new[] { new { kind = "text", heading = "Before you go", text = "Pack water." } }
        };
        if (goesLiveAt != null) body["goesLiveAt"] = goesLiveAt;
        return body;
    }

    private Task<HttpResponseMessage> Publish(object body) => admin.PostAsJsonAsync($"{Path}/{collection}/publish", body);
    private Task<HttpResponseMessage> Save(object body) => admin.PutAsJsonAsync($"{Path}/{collection}", body);
    private Task<HttpResponseMessage> Cancel(int version) => admin.PostAsJsonAsync($"{Path}/{collection}/unschedule", new { version });
    private Task Work() => site.Services.GetRequiredService<Oggio.Api.CollectionSchedule>().Run(default);

    private static async Task<JsonElement> Ok(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task Refused(string field, string detail, HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((field, detail), (problem.GetProperty("field").GetString(), problem.GetProperty("detail").GetString()));
    }

    private async Task<JsonElement> Opened() => await Ok(await admin.GetAsync($"{Path}/{collection}"));
    private async Task<HttpStatusCode> Visit() => (await visitor.GetAsync(Page)).StatusCode;
    private async Task<string?> Tagline() => (await Ok(await visitor.GetAsync(Page))).GetProperty("tagline").GetString();
    private static int Version(JsonElement detail) => detail.GetProperty("version").GetInt32();
    private static string? Status(JsonElement detail) => detail.GetProperty("row").GetProperty("status").GetString();
    private static DateTimeOffset? Time(JsonElement detail) =>
        detail.GetProperty("row").GetProperty("goesLiveAt") is { ValueKind: JsonValueKind.String } at ? at.GetDateTimeOffset() : null;
    private static string[] History(JsonElement detail) =>
        [.. detail.GetProperty("history").EnumerateArray().Select(x => $"{x.GetProperty("actor").GetString()} {x.GetProperty("summary").GetString()}")];

    // L2-330 criteria 6 and 7, and L2-341 criterion 4.
    [Fact]
    public async Task AScheduledCollectionGoesLiveAtItsTimeWithNobodySignedIn()
    {
        var scheduled = await Ok(await Publish(Body(1, "2026-12-21T07:00")));
        Assert.Equal("scheduled", Status(scheduled));
        Assert.Equal(new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero), Time(scheduled));
        Assert.Equal("Test Editor scheduled it for Mon 21 Dec, 07:00", History(scheduled)[0]);

        site.Clock.Advance(new DateTimeOffset(2026, 12, 21, 11, 59, 59, TimeSpan.Zero) - site.Clock.GetUtcNow());
        await Work();
        Assert.Equal(HttpStatusCode.NotFound, await Visit());

        site.Clock.Advance(TimeSpan.FromSeconds(1));
        await Work();
        Assert.Equal("Small outings", await Tagline());
        using var later = site.Browser();
        await site.SignIn(later, "owner@example.org");
        var live = await Ok(await later.GetAsync($"{Path}/{collection}"));
        Assert.Equal(("published", (DateTimeOffset?)null, Version(scheduled) + 1), (Status(live), Time(live), Version(live)));
        Assert.Equal("Schedule published it", History(live)[0]);

        await Work();
        Assert.Equal(Version(live), Version(await Ok(await later.GetAsync($"{Path}/{collection}"))));
    }

    // L2-330 criterion 6: at least 5 minutes and at most 365 days.
    [Fact]
    public async Task ATimeTooSoonOrTooFarChangesNothing()
    {
        const string soon = "Choose a time at least 5 minutes from now.";
        await Refused("goesLiveAt", soon, await Publish(Body(1, "2026-12-18T16:34")));
        await Refused("goesLiveAt", soon, await Publish(Body(1, "2025-12-18T07:00")));
        await Refused("goesLiveAt", "Choose a time within a year.", await Publish(Body(1, "2027-12-18T16:31")));
        await Refused("tagline", "Enter a tagline.", await Publish(Body(1, "2026-12-21T07:00", tagline: "")));
        var untouched = await Opened();
        Assert.Equal(("draft", 1), (Status(untouched), Version(untouched)));
        var first = await Ok(await Publish(Body(1, "2026-12-18T16:35")));
        await Ok(await Publish(Body(Version(first), "2027-12-18T16:30")));
    }

    // Clocks go forward on 14 March 2027, so 2:30 that morning never comes. An hour later does.
    [Fact]
    public async Task ATimeIsReadOnTorontosClock()
    {
        var winter = await Ok(await Publish(Body(1, "2027-01-04T09:15")));
        Assert.Equal(new DateTimeOffset(2027, 1, 4, 14, 15, 0, TimeSpan.Zero), Time(winter));
        var summer = await Ok(await Publish(Body(Version(winter), "2027-07-01T09:15")));
        Assert.Equal(new DateTimeOffset(2027, 7, 1, 13, 15, 0, TimeSpan.Zero), Time(summer));
        var skipped = await Ok(await Publish(Body(Version(summer), "2027-03-14T02:30")));
        Assert.Equal(new DateTimeOffset(2027, 3, 14, 7, 30, 0, TimeSpan.Zero), Time(skipped));
        Assert.Equal("Test Editor scheduled it for Sun 14 Mar, 03:30", History(skipped)[0]);
        // The same time again changes nothing.
        Assert.Equal(Version(skipped), Version(await Ok(await Publish(Body(Version(skipped), "2027-03-14T02:30")))));
    }

    // The latest saved draft goes out, so a save while a time is set may leave nothing missing.
    [Fact]
    public async Task ASaveWhileScheduledKeepsTheTimeAndMustBeFinished()
    {
        var scheduled = await Ok(await Publish(Body(1, "2026-12-21T07:00")));
        await Refused("tagline", "Enter a tagline.", await Save(Body(Version(scheduled), tagline: "")));
        var saved = await Ok(await Save(Body(Version(scheduled), tagline: "Tiny outings")));
        Assert.Equal(("scheduled", Time(scheduled)), (Status(saved), Time(saved)));
        site.Clock.Advance(TimeSpan.FromDays(3));
        await Work();
        Assert.Equal("Tiny outings", await Tagline());
    }

    // L2-330 criterion 7.
    [Fact]
    public async Task CancellingTheScheduleReturnsItToADraft()
    {
        var scheduled = await Ok(await Publish(Body(1, "2026-12-21T07:00")));
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PostAsJsonAsync($"{Path}/{collection}/unschedule", new { version = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Cancel(1)).StatusCode);
        var draft = await Ok(await Cancel(Version(scheduled)));
        Assert.Equal(("draft", (DateTimeOffset?)null), (Status(draft), Time(draft)));
        Assert.Equal("Test Editor cancelled the schedule", History(draft)[0]);
        Assert.Equal("Small outings", draft.GetProperty("draft").GetProperty("tagline").GetString());
        // Nothing is left to cancel, so nothing changes.
        Assert.Equal(Version(draft), Version(await Ok(await Cancel(Version(draft)))));
        site.Clock.Advance(TimeSpan.FromDays(3));
        await Work();
        Assert.Equal(HttpStatusCode.NotFound, await Visit());
    }

    // L2-330 criterion 3: changes to a live page can wait for a time too. The page stays as it is until then.
    [Fact]
    public async Task ChangesToALivePageCanBeScheduled()
    {
        var live = await Ok(await Publish(Body(1)));
        var waiting = await Ok(await Publish(Body(Version(live), "2026-12-21T07:00", "Tiny outings")));
        Assert.Equal("published", Status(waiting));
        Assert.NotNull(Time(waiting));
        Assert.True(waiting.GetProperty("unpublished").GetBoolean());
        Assert.Equal("Small outings", await Tagline());
        site.Clock.Advance(TimeSpan.FromDays(3));
        await Work();
        Assert.Equal("Tiny outings", await Tagline());
    }

    // Once the draft is what families see already, nothing is left to wait for.
    [Fact]
    public async Task UndoingTheChangesClearsTheTime()
    {
        var live = await Ok(await Publish(Body(1)));
        var waiting = await Ok(await Publish(Body(Version(live), "2026-12-21T07:00", "Tiny outings")));
        var undone = await Ok(await Save(Body(Version(waiting))));
        Assert.Null(Time(undone));
        Assert.False(undone.GetProperty("unpublished").GetBoolean());
        Assert.Null(Time(await Ok(await Publish(Body(Version(undone), "2026-12-21T07:00")))));
    }

    [Fact]
    public async Task PublishingNowClearsTheTime()
    {
        var scheduled = await Ok(await Publish(Body(1, "2026-12-21T07:00")));
        var live = await Ok(await Publish(Body(Version(scheduled))));
        Assert.Equal(("published", (DateTimeOffset?)null), (Status(live), Time(live)));
        Assert.Equal(HttpStatusCode.OK, await Visit());
    }

    // Only a publish can carry a time.
    [Fact]
    public async Task ASaveCannotSetATime() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Save(Body(1, "2026-12-21T07:00"))).StatusCode);
}
