// Acceptance Test
// Traces to: L2-247, L2-219
// Description: Saved events and sitter dates stay with their household, reach only its own export and go with either deletion.
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Accounts;
using Oggio.Domain;

namespace Oggio.Tests;

public sealed class RecordsPrivacyTests
{
    private static readonly GooglePerson Maya = new("records-maya", "maya@example.test");
    private static readonly GooglePerson Omar = new("records-omar", "omar@example.test", "Omar Haddad");

    private static async Task<HttpClient> Family(AccountSite site, GooglePerson person)
    {
        var browser = site.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        await site.SignIn(browser, person, "sign-up");
        return browser;
    }

    private static async Task<string> Record(AccountSite site, string email, string? listing, DateOnly? date)
    {
        await using var db = site.Database();
        var key = db.Accounts.Single(x => x.Email == email).HouseholdId!;
        var row = await db.Families.SingleAsync(x => x.Id == key);
        var home = JsonSerializer.Deserialize<Household>(row.Data)!;
        var now = site.Clock.GetUtcNow();
        row.Data = JsonSerializer.Serialize(home with
        {
            Saved = listing == null ? [] : [new SavedEvent(listing, now)],
            SitterBookings = date == null ? [] : [new SitterBooking(date.Value, now)],
        });
        await db.SaveChangesAsync();
        return key;
    }

    private static async Task<JsonElement> Export(AccountSite site, string email)
    {
        Guid id;
        await using (var db = site.Database()) id = db.Accounts.Single(x => x.Email == email).Id;
        await using var scope = site.Services.CreateAsyncScope();
        var (_, content) = await scope.ServiceProvider.GetRequiredService<ExportBuilder>()
            .Build(id, site.Clock.GetUtcNow(), default);
        return JsonDocument.Parse(content).RootElement.Clone();
    }

    private static async Task<HttpResponseMessage> CloseAccount(HttpClient browser)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, "/api/account");
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        return await browser.SendAsync(request);
    }

    [Fact]
    public async Task EachExportListsOnlyItsOwnRecordsAndAnEmptyHouseholdHasEmptyLists()
    {
        await using var site = new AccountSite();
        using var maya = await Family(site, Maya);
        using var omar = await Family(site, Omar);
        await Record(site, Maya.Email, "maya-listing", new(2026, 12, 15));

        var mine = await Export(site, Maya.Email);
        Assert.Equal(1, mine.GetProperty("saved").GetArrayLength());
        Assert.Equal("2026-12-15", mine.GetProperty("sitterBookings")[0].GetProperty("date").GetString());
        var theirs = await Export(site, Omar.Email);
        Assert.Equal(0, theirs.GetProperty("saved").GetArrayLength());
        Assert.Equal(0, theirs.GetProperty("sitterBookings").GetArrayLength());
        Assert.DoesNotContain("2026-12-15", theirs.GetRawText());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EitherDeletionRemovesOneFamilysRecordsAndLeavesTheOthers(bool closeAccount)
    {
        await using var site = new AccountSite();
        using var maya = await Family(site, Maya);
        using var omar = await Family(site, Omar);
        var gone = await Record(site, Maya.Email, "maya-listing", new(2026, 12, 15));
        var kept = await Record(site, Omar.Email, "omar-listing", new(2026, 12, 16));

        using var answer = closeAccount ? await CloseAccount(maya) : await maya.DeleteAsync("/api/household");
        answer.EnsureSuccessStatusCode();

        await using var db = site.Database();
        Assert.False(await db.Families.AnyAsync(x => x.Id == gone));
        var other = JsonSerializer.Deserialize<Household>((await db.Families.SingleAsync(x => x.Id == kept)).Data)!;
        Assert.Equal("omar-listing", Assert.Single(other.Saved).ListingId);
        Assert.Equal(new DateOnly(2026, 12, 16), Assert.Single(other.SitterBookings).Date);
    }
}
