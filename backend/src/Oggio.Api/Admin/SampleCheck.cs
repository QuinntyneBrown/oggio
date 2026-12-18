using System.Globalization;
using Oggio.Application;
using Oggio.Application.Outings;
using Oggio.Domain;

namespace Oggio.Api;

public sealed record EventFacts(string Organiser, string Date, string StartTime, string City,
    double? Distance, int? DriveMinutes, int? MinAge, int? MaxAge, string[] Activity, string? Category,
    decimal? Price, bool Verified, string? Reason, string CheckedAt)
{
    /// <summary>The tags staff gave the event, which a picker's query can read (L2-396). Admin only.</summary>
    public string[] Tags { get; init; } = [];
}

public sealed record SampleCheck(int Count, int Total, string CheckedAt, bool OutsideDates)
{
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
    private static DateTime Local(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Toronto).DateTime;
    private static string Stamp(DateTimeOffset now) => Local(now).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    internal static SampleCheck Summary(CarouselDraft draft, IEnumerable<PickedEvent> chosen, DateTimeOffset now)
    {
        var day = DateOnly.FromDateTime(Local(now));
        return new(chosen.Count(e => e.Facts is { Reason: null }), draft.EventIds.Length, Stamp(now),
            draft.ShowFrom > day || draft.ShowUntil < day);
    }

    // Only Admin requests this projection. Run the same first-visit schedule on the full snapshot,
    // before restricting the picker to published cards or applying an editor's search.
    internal static CarouselEvent[] Build(CarouselEvent[] events, Listing[] listings, bool merged,
        Catalog catalog, ITravel travel, DateTimeOffset now, Place? origin = null)
    {
        var home = catalog.Places["Toronto"];
        // The distance and drive an editor reads can start elsewhere. The reason never does.
        var from = origin ?? home;
        var local = Local(now);
        var family = new Household(new Dictionary<string, string[]>
        {
            ["travel"] = ["30"], ["cars"] = ["One"], ["child1-age"] = ["8"], ["child2-age"] = ["5"]
        }, home)
        {
            Plans = [new(Guid.Empty, "Lunch", local.DayOfWeek.ToString(), "12:00", "13:00")]
        };
        var day = Schedule.Options(family, listings, travel, now, 1, catalog, merged).Single();
        var eligible = day.Eligible.Select(x => Verification.EventId(x.Event)).ToHashSet();
        var picks = Ranking.Choose(day.Eligible, []).Select(x => Verification.EventId(x.Event)).ToHashSet();
        var stamp = Stamp(now);

        EventFacts Facts(CarouselEvent e)
        {
            var item = e.Listing;
            var start = Local(e.Start);
            var verified = item?.VerifiedAt is { } at && at <= now && Local(at).Date == local.Date &&
                !item.NeedsAvailabilityCheck(now);
            int? minutes = item == null ? null : travel.Minutes(home, item, false);
            var place = item == null ? home : new Place(item.Latitude, item.Longitude, home.Zone);
            string? Reason()
            {
                if (start.Date != local.Date) return "Different day. Choose an event today.";
                if (item == null) return "No verified listing for Today.";
                if (picks.Contains(e.Card.Id)) return "Already featured as a Today pick.";
                if (eligible.Contains(e.Card.Id)) return picks.Count > 0 ? null : "No Today picks for this household yet.";
                if (minutes > family.TravelLimit()) return "Beyond the 30-minute drive limit.";
                var leave = start.AddMinutes(-minutes!.Value);
                if (leave < local) return "Leave by " + leave.ToString("h:mm tt", CultureInfo.InvariantCulture) +
                    ". It’s too late to arrive.";
                if (!verified) return "Not verified today.";
                if (item.HoursUncertain || item.End <= item.Start) return "The event hours need confirmation.";
                if (item.RegistrationClosed(now)) return "Registration has closed.";
                if (!item.FitsAges([5, 8])) return "The age range excludes a child aged 5 or 8.";
                return "Conflicts with the noon to 1 PM plan including travel.";
            }
            return new(e.Organiser, start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                start.ToString("HH:mm", CultureInfo.InvariantCulture), place.NearestCity(catalog) ?? "",
                Math.Round(from.KilometresTo(place.Latitude, place.Longitude), 1),
                item == null ? null : travel.Minutes(from, item, false), item?.MinAge, item?.MaxAge,
                item?.Interests ?? [], item?.Category, item == null ? 16.37m : item.Price, verified, Reason(), stamp);
        }
        return [.. events.Select(e => e with { Card = e.Card with { Facts = Facts(e) } })];
    }
}
