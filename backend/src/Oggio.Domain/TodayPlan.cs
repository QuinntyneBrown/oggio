namespace Oggio.Domain;

// A one-off plan made from a pick. It holds the listing's public facts and the one-way trip, and
// reserves the household's time on its own date only. Nothing about the household is copied.
public sealed record TodayPlan(Guid Id, string Title, string Venue, DateOnly Date, DateTimeOffset Start,
    DateTimeOffset End, string EventId, string Url, int Minutes)
{
    public const int Limit = 5;

    // Preserve the existing uppercase plan format and use the same occurrence as the event page.
    public static string EventIdOf(Listing item) => Verification.EventId(item).ToUpperInvariant();

    // The family leaves home before the plan and is back after it. Another trip must fit outside both legs.
    public bool Overlaps(DateTimeOffset leave, DateTimeOffset back) =>
        leave < End.AddMinutes(Minutes) && back > Start.AddMinutes(-Minutes);
}
