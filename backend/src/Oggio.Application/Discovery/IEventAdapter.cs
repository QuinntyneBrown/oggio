using Oggio.Domain;
namespace Oggio.Application.Discovery;

public interface IEventAdapter
{
    string Format { get; }
    IEnumerable<Listing> Parse(Source source, string content);
    CalendarDetail Detail(Source source, string content) => new(Parse(source, content).ToArray());
    (IEnumerable<Listing> Listings, DateTimeOffset? GeneratedAt) Read(Source source, string content)
        => (Parse(source, content), null);
}

// An optional digest covers the event page outside a missing group of
// publisher labels. Only the adapter that knows the layout can provide it.
public record CalendarDetail(Listing[] Listings, string? AudienceDigest = null, bool MissingAudience = false)
{
    public AudienceCandidate[] Unlabelled { get; init; } = [];
}

// Apply the same link and closure checks as a listing. Expose only the
// schedule to the local audit, even if the timetable is otherwise complete.
public sealed class AudienceCandidate(Listing item)
{
    internal PendingSchedule? Check(CalendarLink link, DetailChecks checks, ServiceHours? hours) =>
        !item.UnknownEnd && !item.HoursUncertain && item.StartConflict == null &&
        link.Matches(item) && checks.SamePage(link.Url, item.Url) &&
        hours?.Closures.Any(c => c.Overlaps(item)) != true
            ? new(item.Title, item.Venue, item.Start, item.End, item.Url) : null;
}
