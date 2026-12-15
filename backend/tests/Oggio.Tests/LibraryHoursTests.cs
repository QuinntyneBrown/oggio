// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the library hours reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public sealed class LibraryHoursTests
{
    private static readonly Source Calendar = new("Toronto", "toronto-library",
        new("https://calendar.example/data"), "America/Toronto", true, "https://calendar.example/licence",
        Enumerable.Range(1, 30).ToDictionary(i => $"Branch {i}", i => new Venue(43.65, -79.38, $"Branch {i} Library")))
        { HolidayProvince = "ON" };

    private static object[] Day(DateOnly day, int size, bool? repeats = false,
        int start = 10, int minutes = 60, bool full = false)
    {
        var time = day.ToDateTime(new TimeOnly(start, 0));
        return Enumerable.Range(1, size).Select(i => new
        {
            EventID = i.ToString("x24"), Title = "Story circle", Status = "ACTIVE",
            LocationName = $"Branch {i}", Audiences = "School Age Children (6-12)",
            StartDateLocal = day, StartTime = time, EndTime = time.AddMinutes(minutes),
            IsFull = full, RegistrationClosed = false, RegistrationIsFull = false, IsRecurring = repeats
        }).ToArray();
    }

    private static Listing[] Parse(object[] records, bool enabled = true) => new LibraryAdapter()
        .Parse(enabled ? Calendar : Calendar with { HolidayProvince = null },
            JsonSerializer.Serialize(new { success = true, result = new { records, total = records.Length } })).ToArray();

    [Theory]
    [InlineData(2032, 2, 27)]
    [InlineData(2038, 12, 31)]
    [InlineData(2039, 3, 6)]
    [InlineData(2040, 10, 30)]
    public void SelectsLocalDaysIncludingComparisonDatesButOnlyPublishesThePlanningWindow(int year, int month, int day)
    {
        var first = new DateOnly(year, month, day);
        var adapter = new LibraryAdapter();
        var source = Calendar with { Url = new("https://calendar.example/data?resource_id=feed&limit=16000") };
        string[] Days(Source selected)
        {
            var uri = adapter.Page(selected, first, null);
            Assert.Equal(source.Url.GetLeftPart(UriPartial.Path), uri.GetLeftPart(UriPartial.Path));
            Assert.StartsWith(source.Url.Query + "&filters=", uri.Query);
            using var query = JsonDocument.Parse(Uri.UnescapeDataString(uri.Query.Split("&filters=")[1]));
            return query.RootElement.GetProperty("StartDateLocal").EnumerateArray().Select(x => x.GetString()!).ToArray();
        }
        var dates = Enumerable.Range(-7, 44).Select(first.AddDays).ToArray();
        var text = dates.Select(d => d.ToString("O")).ToArray();
        Assert.Equal(text, Days(source));
        Assert.Equal(text[7..37], Days(source with { HolidayProvince = null }));
        var records = dates.SelectMany(d => Day(d, 1, start: 19)).ToArray();
        var json = JsonSerializer.Serialize(new { success = true, result = new { records, total = records.Length } });
        var retained = adapter.ParsePage(source, first, json).ToArray();
        Assert.Equal(text[7..37], retained.Select(x =>
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(x.Start, source.Zone).ToString("yyyy-MM-dd")));
        Assert.Null(adapter.NextCursor(json));
        Assert.Throws<InvalidDataException>(() => adapter.Page(source, first, "next"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(29)]
    public void UsesComparisonDaysAcrossBothWindowEdges(int offset)
    {
        var holiday = new DateOnly(2033, 7, 1);
        object[] records = [.. Day(holiday, 2, true), .. Day(holiday.AddDays(-7), 30, full: true),
            .. Day(holiday.AddDays(-3), 30, full: true), .. Day(holiday.AddDays(7), 30, full: true)];
        var json = JsonSerializer.Serialize(new { success = true, result = new { records, total = records.Length } });
        var rows = new LibraryAdapter().ParsePage(Calendar, holiday.AddDays(-offset), json).ToArray();
        Assert.Equal(2, rows.Length);
        Assert.All(rows, row => Assert.True(row.HoursUncertain));
    }

    // A Friday public holiday with a quiet Saturday. Closed bookings still
    // indicate a branch with scheduled activity on each comparison day.
    [Fact]
    public void RequiresSeveralBusyDatesIncludingOneAfterTheQuietPeriod()
    {
        var holiday = new DateOnly(2033, 7, 1);
        object[] before = [.. Day(holiday.AddDays(-4), 30, full: true), .. Day(holiday.AddDays(-3), 30, full: true),
            .. Day(holiday.AddDays(-2), 30, full: true)];
        object[] quiet = [.. Day(holiday, 2, true), .. Day(holiday.AddDays(1), 4, true),
            .. Day(holiday.AddDays(1), 1, start: 14)];
        object[] complete = [.. before, .. quiet, .. Day(holiday.AddDays(3), 30, full: true)];
        Assert.All(Parse([.. before, .. quiet]), row => Assert.False(row.HoursUncertain));
        Assert.All(Parse(complete, false), row => Assert.False(row.HoursUncertain));
        var held = Parse(complete);
        Assert.Equal(7, held.Length);
        Assert.All(held, row => Assert.True(row.HoursUncertain));
    }

    [Fact]
    public void UncertainHoursRemainAuditableWithoutGainingVerificationOrAppearingInSearch()
    {
        var sample = Assert.Single(Parse(Day(new(2038, 5, 8), 1)));
        var now = sample.Start.AddHours(-6);
        var catalog = new Catalog([], []);
        FeedSnapshot Feed(Listing item) => new(Calendar.Url.AbsoluteUri, now.AddHours(-3), null, null, [item]);
        var held = Assert.Single(Verification.Check(Feed(sample), [sample with { HoursUncertain = true }], now, catalog));
        Assert.Null(held.VerifiedAt);
        Assert.Empty(Verification.Merge([Feed(held)], now));
        var status = FeedHealth.Success(Feed(held), null);
        Assert.Equal(1, status.UncertainHours);
        Assert.Equal(1, status.Upcoming);
        var restored = Assert.Single(Verification.Check(Feed(held), [sample], now, catalog));
        Assert.Null(restored.VerifiedAt);
        Assert.Single(Verification.Merge([Feed(restored)], now));
        Assert.Equal(now, Assert.Single(Verification.Check(Feed(restored), [sample], now, catalog)).VerifiedAt);
    }

    [Fact]
    public void KeepsOrdinaryQuietDaysAndHolidaySchedulesWithIndependentProgrammes()
    {
        var holiday = new DateOnly(2033, 7, 1);
        object[] busy = [.. Day(holiday.AddDays(-2), 29), .. Day(holiday.AddDays(-3), 29), .. Day(holiday.AddDays(4), 29)];
        object[] normal = [.. busy, .. Day(holiday, 2), .. Day(holiday.AddDays(-4), 1, true),
            .. Day(holiday.AddDays(1), 8, true)];
        Assert.All(Parse(normal), row => Assert.False(row.HoursUncertain));
        Assert.All(Parse([.. busy, .. Day(holiday, 4, null)]), row => Assert.False(row.HoursUncertain));
        Assert.All(Parse([.. Day(holiday.AddDays(-2), 30), .. Day(holiday.AddDays(2), 30), .. Day(holiday, 1, true)]),
            row => Assert.False(row.HoursUncertain));
    }

    [Theory]
    [InlineData(2034, 12, 31, 130, 13)]
    [InlineData(2035, 6, 30, 60, 11)]
    [InlineData(2037, 6, 30, 240, 14)]
    public void DetectsAnUnusualLateTailFromActualEndTimes(int year, int month, int day, int length, int hour)
    {
        var eve = new DateOnly(year, month, day);
        object[] entries = [.. Day(eve, 22, minutes: length), .. Day(eve, 1, true, hour - 1), .. Day(eve, 2, true, hour)];
        var rows = Parse(entries);
        Assert.Equal(2, rows.Count(row => row.HoursUncertain));
        var zone = TimeZoneInfo.FindSystemTimeZoneById(Calendar.Zone);
        Assert.All(rows.Where(row => row.HoursUncertain),
            row => Assert.Equal(hour, TimeZoneInfo.ConvertTime(row.Start, zone).Hour));
        Assert.All(Parse([.. entries, .. Day(eve, 1, start: 15)]), row => Assert.False(row.HoursUncertain));
        Assert.All(Parse([.. entries, .. Day(eve, 5, true, 16)]), row => Assert.False(row.HoursUncertain));
        Assert.All(Parse([.. entries, .. Day(eve, 1, null, 16)]), row => Assert.False(row.HoursUncertain));
    }
}
