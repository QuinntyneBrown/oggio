// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the published sessions reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using AngleSharp.Html.Parser;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class PublishedSessionsTests
{
    private const string Zone = "America/Toronto";
    private static readonly DateTimeOffset Start = new(2032, 12, 31, 16, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset End = Start.AddMonths(6).AddHours(3);

    internal static object Row(DateTimeOffset start)
    {
        var end = start.AddHours(3);
        var local = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(start, Zone);
        return new
        {
            key = FormattableString.Invariant($"{start:yyyy-MM-ddTHH:mm:ss}Z-{end:yyyy-MM-ddTHH:mm:ss}Z"),
            month = FormattableString.Invariant($"{local:MMM}"), day = FormattableString.Invariant($"{local:dd}"),
            label = FormattableString.Invariant($"{local:ddd MMM d, h:mmtt} – {local.AddHours(3):ddd MMM d, h:mmtt}")
        };
    }

    internal static string Page(params object[] rows)
    {
        var payload = "af:I[4008]\n1e:" + JsonSerializer.Serialize(new object[] { "card", new { rows } }) + "\n";
        var label = JsonSerializer.SerializeToElement(rows[0]).GetProperty("label").GetString();
        return $"<h3>Additional Dates &amp; Times:</h3><ul><li><span>Day</span><span>{label}</span><a>Tickets</a></li></ul>" +
            "<script>self.__next_f.push([1," + JsonSerializer.Serialize(payload) + "])</script>";
    }

    private static (DateTimeOffset Start, DateTimeOffset End)[] Read(string html)
    {
        using var page = new HtmlParser().ParseDocument(html);
        return PublishedSessions.Read(page, Zone, Start, End);
    }

    [Fact]
    public void PreservesOnlyExplicitDatesAcrossYearAndDaylightChanges()
    {
        var items = Read(Page(Row(Start), Row(Start.AddDays(4)), Row(End.AddHours(-3))));
        Assert.Equal([Start, Start.AddDays(4), End.AddHours(-3)], items.Select(item => item.Start));
        Assert.Equal(End, items.Last().End);
    }

    [Fact]
    public void RejectsConflictingOrUnavailableLists()
    {
        var page = Page(Row(Start));
        Assert.Single(Read(page));
        Assert.Empty(Read(page.Replace("Tickets", "Sold out")));
        Assert.Empty(Read(page.Replace("16:00:00Z-", "17:00:00Z-")));
        Assert.Empty(Read(page.Replace("11:00AM", "11:30AM")));
        Assert.Empty(Read(page.Replace("Additional Dates", "Related Listings")));
        Assert.Empty(Read(Page(Row(Start), Row(End))));
        Assert.Empty(Read(Page(Row(Start), Row(Start))));
        Assert.Empty(Read(page + page));
    }
}
