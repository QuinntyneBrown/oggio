// Acceptance Test
// Traces to: L2-044, L2-057
// Description: Verify family access comes only from a programme's own explicit invitation and never overrides restrictions.
using Oggio.Application.Discovery;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class FamilyDropInTests
{
    private static readonly Source City = CalendarIndexTests.Calendar with
    {
        Format = "local-program", Url = new("https://www.mississauga.ca/events/open-studio/")
    };
    private const string Page = """
        <html><main><h1 class=event-title>Spring Open Studio</h1>
        <p class=lead>Join us for free family crafts at Hall!</p>
        <div class=event-content>
            <p>Drop in for painting with children and their caregivers.</p>
            <p>Children must be accompanied by an adult.</p>
        </div>
        <div aria-label="Event location"><a>Hall</a></div>
        <ul class="recurring-events-schedule">
          <li><a href="?eventdate=2032-05-08T12%253A00%253A00&schedule=22">Saturday May 8, 2032</a>
              <span class=event-time>12:00 p.m. to 1:30 p.m.</span></li>
          <li><a href="?eventdate=2032-05-15T14%3A00%3A00&schedule=23">Saturday May 15, 2032</a>
              <span class=event-time>2:00 p.m. to 3:30 p.m.</span></li>
        </ul></main></html>
        """;
    private readonly LocalProgramAdapter parser = new(LocalData.Load());

    [Fact]
    public void AProgrammesOwnInvitationAndSupervisionTermsCanEstablishFamilyAccess()
    {
        var rows = parser.Parse(City, Page).ToArray();
        Assert.Equal([8, 15], rows.Select(e => e.Start.Day));
        Assert.Equal([16, 18], rows.Select(e => e.Start.UtcDateTime.Hour));
        Assert.All(rows, e =>
        {
            Assert.Equal(0, e.Price);
            Assert.Contains("adult supervision", e.Audience);
            Assert.Equal(TimeSpan.FromMinutes(90), e.End - e.Start);
        });
        var version = Page.Replace("children and their caregivers", "kids and parents alike")
            .Replace("Children must be accompanied by an adult.", "Adult supervision is required, please check in.");
        Assert.Equal(2, parser.Parse(City, version).Count());
    }

    [Theory]
    [InlineData("No registration is needed.", true)]
    [InlineData("No pre-registration required.", true)]
    [InlineData("No registration needed—just drop in and play!", true)]
    [InlineData("No registration needed—just drop in with a reserved ticket.", false)]
    [InlineData("Adult supervision is required, but no pre-registration is needed—just drop in!", true)]
    [InlineData("No registration is needed for demonstrations.", false)]
    [InlineData("No registration is needed. Book a slot before arrival.", false)]
    [InlineData("No registration is needed. <a href='/signup'>Apply here</a>", false)]
    [InlineData("Free family activities every weekend.", false)]
    public void OnlyAnExplicitUnqualifiedStatementConfirmsWalkInAccess(string note, bool expected)
    {
        var html = Page.Replace("an adult.</p>", $"an adult.</p><p>{note}</p>");
        foreach (var labels in new[] { "", "<div aria-label='Event age groups'><span class=small>Family</span></div>" })
        {
            var rows = parser.Parse(City, html.Replace("</main>", labels + "</main>")).ToArray();
            Assert.Equal(2, rows.Length);
            Assert.All(rows, e => Assert.Equal(expected, e.Audience!.Contains("no advance registration")));
        }
    }

    [Theory]
    [InlineData("children and their caregivers", "your friends")]
    [InlineData("Drop in", "Return")]
    [InlineData("must be accompanied", "can be accompanied")]
    [InlineData("accompanied by an adult", "accompanied by an adult. For ages six to nine")]
    [InlineData("their caregivers", "their caregivers, members only")]
    [InlineData("their caregivers", "their caregivers. No registration is needed for members")]
    [InlineData("their caregivers", "their caregivers. Registration is required")]
    [InlineData("their caregivers", "their caregivers. Event cancelled")]
    [InlineData("their caregivers", "their caregivers aged 18+")]
    [InlineData("their caregivers", "their caregivers on June 10")]
    [InlineData("<div class=event-content>", "<div hidden class=event-content>")]
    [InlineData("<p class=lead>", "<p class=lead aria-hidden=true>")]
    [InlineData("<p>Children", "<h3>Another programme</h3><p>Children")]
    [InlineData("</main>", "<div aria-label='Event age groups'><span class=small>Adults</span></div></main>")]
    [InlineData("</main>", "<div aria-label='Event age groups'></div></main>")]
    public void DoesNotOverrideRestrictionsOrBorrowAnInvitation(string before, string after)
    {
        Assert.NotEqual(Page, Page.Replace(before, after));
        Assert.Empty(parser.Parse(City, Page.Replace(before, after)));
    }

    [Theory]
    [InlineData("Free parking at Hall")]
    [InlineData("Free family crafts with admission")]
    [InlineData("Free family crafts at Another Site")]
    [InlineData("Free family crafts if you register")]
    [InlineData("Tickets for free family crafts")]
    public void DistinguishesPricesFromInvitations(string claim)
    {
        var rows = parser.Parse(City, Page.Replace("Join us for free family crafts at Hall!", claim)).ToArray();
        Assert.Equal(2, rows.Length);
        Assert.All(rows, e => Assert.Null(e.Price));
    }

    [Fact]
    public void APricePanelWinsAndAContradictoryOrHiddenDateIsSkipped()
    {
        const string quote = "<div class=price><span class=label>Tickets start at</span>: <span class=value>$8</span></div>";
        var page = Page.Replace("</main>", quote + "</main>");
        var later = Assert.Single(parser.Parse(City, page.Replace("12:00 p.m.", "1:00 p.m.")));
        Assert.Null(later.Price);
        Assert.Equal(8m, later.TicketQuote?.Minimum);
        Assert.Equal(15, later.Start.Day);
        Assert.Equal(8, Assert.Single(parser.Parse(City, page.Replace("Saturday May 15", "Cancelled Saturday May 15"))).Start.Day);
        Assert.Equal(8, Assert.Single(parser.Parse(City, page.Replace("T14%3A", "T15%3A"))).Start.Day);
        Assert.Empty(parser.Parse(City, page.Replace("<li>", "<li hidden>")));
    }
}
