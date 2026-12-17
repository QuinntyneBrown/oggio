// Acceptance Test
// Traces to: L2-265, L2-274
// Description: List, search and page the upload history of every admin.
using System.Net;
using System.Net.Http.Json;
using Site = Oggio.Tests.AdminApiTests.Site;

namespace Oggio.Tests;

public class AdminImportHistoryTests
{
    private const string Root = "/api/admin/jobs/imports";

    private sealed record Item(string Id, string FileName, int Length, string? By, DateTimeOffset At, string Status,
        int? Rows);
    private sealed record Page(int Total, int Number, Item[] Items);
    private sealed record Run(string Id);

    private static async Task<string> Reserve(HttpClient client, string name, int length = 2)
    {
        using var response = await client.PostAsJsonAsync(Root,
            new { requestId = Guid.NewGuid(), fileName = name, length, destination = "drafts" });
        return (await response.Content.ReadFromJsonAsync<Run>())!.Id;
    }

    private static async Task Accept(HttpClient client, string name)
    {
        var id = await Reserve(client, name);
        await client.PutAsync($"{Root}/{id}/parts/0", new ByteArrayContent("[]"u8.ToArray()));
        await client.PostAsync($"{Root}/{id}/check", null);
    }

    private static async Task<Page> Read(HttpClient client, string query = "") =>
        (await client.GetFromJsonAsync<Page>(Root + query))!;

    [Fact]
    public async Task EveryAdminSeesEveryUploadNewestFirstSixAtATime()
    {
        await using var site = new Site();
        using var visitor = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(Root)).StatusCode);
        using var owner = site.Browser();
        await site.SignIn(owner, AdminApiTests.Owner);
        Assert.Empty((await Read(owner)).Items);
        await owner.PostAsJsonAsync("/api/admin/admins", new { email = "editor@example.org", role = "Editor" });
        using var editor = site.Browser();
        await site.SignIn(editor, "editor@example.org");

        // Made at the same moment, so only the tie-breaker keeps their order.
        for (var i = 1; i <= 7; i++) await Accept(owner, $"file-{i}.json");
        var first = await Read(editor);
        var second = await Read(editor, "?page=2");
        Assert.Equal((7, 1, 6), (first.Total, first.Number, first.Items.Length));
        Assert.Equal((2, 1), (second.Number, second.Items.Length));
        Assert.Equal(7, first.Items.Concat(second.Items).Select(item => item.Id).Distinct().Count());
        Assert.Equal(first.Items.Select(item => item.Id), (await Read(owner)).Items.Select(item => item.Id));
        // A page past the end is the last one.
        Assert.Equal(2, (await Read(editor, "?page=99")).Number);

        site.Clock.Advance(TimeSpan.FromMinutes(5));
        await Accept(editor, "latest.json");
        var latest = (await Read(owner)).Items[0];
        Assert.Equal(("latest.json", 2, "Checked", 0), (latest.FileName, latest.Length, latest.Status, latest.Rows));
        Assert.Equal(site.Clock.GetUtcNow(), latest.At);
        Assert.NotNull(latest.By);
    }

    [Fact]
    public async Task SearchCoversFileAndUploaderWithinAStatus()
    {
        await using var site = new Site();
        using var owner = site.Browser();
        await site.SignIn(owner, AdminApiTests.Owner);
        await Accept(owner, "Hove_100%.json");
        await Accept(owner, "lewes.json");
        await Reserve(owner, "hove-summer.json");
        await owner.PostAsync($"{Root}/{await Reserve(owner, "hove-arts.json")}/cancel", null);

        async Task<string[]> Names(string query) =>
            (await Read(owner, query)).Items.Select(item => item.FileName).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(["Hove_100%.json", "hove-arts.json", "hove-summer.json"], await Names("?q=%20HOVE%20"));
        Assert.Equal(["Hove_100%.json"], await Names("?q=hove&status=accepted"));
        Assert.Equal(["hove-arts.json"], await Names("?status=cancelled"));
        Assert.Equal(["hove-summer.json"], await Names("?status=unfinished"));
        // The words are matched as they are, not as a pattern.
        Assert.Equal(["Hove_100%.json"], await Names("?q=0%25"));
        Assert.Empty(await Names("?q=hove%25arts"));
        var uploader = (await Read(owner)).Items[0].By!;
        Assert.Equal(4, (await Names("?q=" + Uri.EscapeDataString(uploader.ToUpperInvariant()))).Length);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.GetAsync(Root + "?status=other")).StatusCode);
    }

    [Fact]
    public async Task AnUploadOutlivesTheAccessOfWhoeverMadeIt()
    {
        await using var site = new Site();
        using var owner = site.Browser();
        await site.SignIn(owner, AdminApiTests.Owner);
        await owner.PostAsJsonAsync("/api/admin/admins", new { email = "editor@example.org", role = "Editor" });
        using var editor = site.Browser();
        await site.SignIn(editor, "editor@example.org");
        await Accept(editor, "events.json");
        var people = await owner.GetFromJsonAsync<AdminRow[]>("/api/admin/admins");
        var id = people!.Single(person => person.Email == "editor@example.org").Id;
        Assert.True((await owner.DeleteAsync("/api/admin/admins/" + id)).IsSuccessStatusCode);
        Assert.Null(Assert.Single((await Read(owner)).Items).By);
        Assert.Equal(HttpStatusCode.Unauthorized, (await editor.GetAsync(Root)).StatusCode);
    }

    private sealed record AdminRow(string Id, string Email);
}
