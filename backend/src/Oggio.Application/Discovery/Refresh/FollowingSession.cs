using Oggio.Domain;

namespace Oggio.Application.Discovery;

// A detail link is a lead, never a schedule. Only the last advertised
// date of a repeated event may supply one more link. Re-read that page
// on each pass so an edited or removed link cannot leave a stale date.
internal sealed record LastSession(CalendarLink Card) : CalendarLink(Card.Url, Card.Day, Card.Series)
{
    public override bool PublishesSchedule() => false;

    public static void Identify(CalendarLink[] links)
    {
        var series = links.Select((card, position) => (card, position))
            .Where(pair => pair.card is { Day: not null, Slot: { Venue: not null, End: not null } })
            .GroupBy(pair => (pair.card.Slot!.Title, pair.card.Slot.Venue));
        foreach (var run in series)
        {
            if (!run.DistinctBy(pair => pair.card.Day).Skip(1).Any()) continue;
            var (last, index) = run.MaxBy(pair => pair.card.Slot!.Start);
            links[index] = new LastSession(last) { Slot = last.Slot };
        }
    }
}

internal sealed record FollowingSession(Uri Page, Uri Parent, PublishedStart Previous, DateTimeOffset Before)
    : CalendarLink(Page, null, false)
{
    // Before is the moving horizon, checked again by Matches. Only the
    // publisher's evidence can identify a previously observed continuation.
    public override object Evidence() => new { Parent, Previous };

    public override bool Matches(Listing item) =>
        item.Title == Previous.Title && item.Venue == Previous.Venue &&
        Previous.Free == (item.Price == 0) && !item.UnknownEnd &&
        item.Start >= Previous.End && item.Start < Before;
}
