// Acceptance Test
// Traces to: L2-265, L2-267, L2-268
// Description: Upload an event file in bounded parts, check it on the server and cancel without writing anything.
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Admin;
using Oggio.Infrastructure;
using Site = Oggio.Tests.AdminApiTests.Site;

namespace Oggio.Tests;

public class AdminImportUploadTests
{
    private const string Root = "/api/admin/jobs/imports";
    private const int Part = 16 * 1024;

    private sealed record Run(string Id, string Status, int Received, int? Rows, string? Error);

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

    private static async Task<Run> Upload(HttpClient client, byte[] file, int size = Part)
    {
        var run = await Read(client.PostAsJsonAsync(Root, Reservation(file.Length)));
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
    public async Task ReservationsKeepTheLimitsAndRepeatSafely()
    {
        await using var site = new Site();
        using var owner = site.Browser();
        await site.SignIn(owner, AdminApiTests.Owner);
        await Read(owner.PostAsJsonAsync(Root, Reservation(ImportFile.MaxBytes, "EVENTS.JSON")));
        foreach (var bad in new[] { Reservation(ImportFile.MaxBytes + 1), Reservation(2, "events.csv") })
            Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(Root, bad)).StatusCode);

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
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge,
            (await Put(owner, first.Id, 2, new byte[Part + 1])).StatusCode);
    }

    [Fact]
    public async Task TheServerCountsRowsAndExplainsEachFileProblem()
    {
        await using var site = new Site();
        using var owner = site.Browser();
        await site.SignIn(owner, AdminApiTests.Owner);
        Assert.Equal(5000, (await Upload(owner, Events(5000))).Rows);
        // A two-byte character split between parts arrives whole, after a byte order mark.
        var split = Encoding.UTF8.GetPreamble().Concat("[\"é\"]"u8.ToArray()).ToArray();
        var checkedRun = await Upload(owner, split, 6);
        Assert.Equal(("Checked", 1), (checkedRun.Status, checkedRun.Rows));

        foreach (var (file, words) in new[]
        {
            (Events(5001), "5,001 events"), (Events(0), "no events"), ("{}"u8.ToArray(), "“events” array"),
            ("[{},\n oops]"u8.ToArray(), "line 2, column 2"), (new byte[] { 0x5B, 0xFF, 0x5D }, "UTF-8"),
            (Array.Empty<byte>(), "valid JSON")
        })
        {
            var failed = await Upload(owner, file);
            Assert.Equal("Failed", failed.Status);
            Assert.Contains(words, failed.Error);
        }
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
