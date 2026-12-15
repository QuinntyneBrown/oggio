// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the programme performance reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using static Oggio.Tests.ProgrammeTablesTests;

namespace Oggio.Tests;

public sealed class ProgrammePerformanceTests
{
    private static string Sets() => Page("", Activity("<b>Blue stage</b> with artists", "10am - 5:30pm", "Hall B",
        "<span>Blue stage welcomes all ages. <b>Story time</b> - 10am- 11am, " +
        "<b>The Blues</b> 1:30 – 2pm, <strong>New Heights</strong> 3 - 4 pm.</span>"),
        "<div class=slide_caption>Enjoy live music on the Blue stage</div>");

    private static Listing[] Check(string html)
    {
        var data = LocalData.Load();
        var rows = Verification.Check(null, Read(html),
            new DateTimeOffset(2030, 3, 4, 0, 0, 0, TimeSpan.Zero), data);
        return SearchTopics.Include(rows, data).OrderBy(x => x.Start).ToArray();
    }

    [Fact]
    public void ReadsIndividualSetsAndKeepsUnrelatedActivitiesSeparate()
    {
        var shows = Check(Sets());
        Assert.Equal(["Story time", "The Blues", "New Heights"], shows.Select(x => x.Title));
        Assert.Equal([14, 17, 19], shows.Select(x => x.Start.UtcDateTime.Hour));
        Assert.Equal([60, 30, 60], shows.Select(x => (int)(x.End - x.Start).TotalMinutes));
        Assert.Contains("Books", shows[0].Interests);
        Assert.DoesNotContain("Live music", shows[0].Interests);
        Assert.All(shows.Skip(1), x => Assert.Contains("Live music", x.Interests));
        Assert.All(shows, x => Assert.Null(x.Price));
        var other = Check(Sets().Replace("on the Blue", "on the Red"));
        Assert.All(other, x => Assert.DoesNotContain("Live music", x.Interests));
    }

    [Theory]
    [InlineData("10am-", "9am-")]
    [InlineData("4 pm.", "6 pm.")]
    [InlineData("2pm,", "4pm,")]
    [InlineData("1:30 – 2pm,", "")]
    [InlineData("3 - 4 pm", "3 - 4")]
    [InlineData("all ages", "ages 14+")]
    [InlineData("all ages", "members")]
    [InlineData("Blue stage welcomes", "Red stage welcomes")]
    [InlineData("New Heights", "Cancelled")]
    [InlineData("The Blues", "Secret <s>group</s>")]
    [InlineData("The Blues", "An act at 3pm")]
    public void RejectsIncompleteOrConflictingRunningOrders(string before, string after)
    {
        var html = Sets();
        Assert.Contains(before, html);
        Assert.Empty(Check(html.Replace(before, after)));
    }
}
