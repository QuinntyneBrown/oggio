using System.Globalization;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public record EarlierChoice(int Rank, FamilyOption Option, DateTimeOffset LeaveBy, DateTimeOffset FallbackLeaveBy);

// A change of plans while still at home. This uses the same eligible list
// as the main search, including any departure and return constraints.
public record FamilyBackup(int Rank, FamilyOption Option, DateTimeOffset DecisionAt, DateTimeOffset LeaveBy)
{
    private static DateTimeOffset Departure(FamilyOption o, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(o.Trip?.LeaveBy ?? o.Event.Start.AddMinutes(-o.Minutes), zone);

    private static int Travel(FamilyOption o) => o.Trip?.TravelMinutes ?? o.Minutes;

    private static bool Checked(FamilyOption option, DateTimeOffset now) =>
        option.EarlierPart == null && option.Event is
        {
            UnknownEnd: false, HoursUncertain: false, StartConflict: null, VerifiedAt: { } at,
            Facility: null or { Status: Notice.NoneListed }
        } item && !item.NeedsAvailabilityCheck(now) && Verification.Fresh(at, now);

    private static bool Different(Listing main, Listing other, Place site)
    {
        static bool Same(string a, string b) => CultureInfo.InvariantCulture.CompareInfo.Compare(a, b,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreSymbols) == 0;
        // A library and a pool can have different names but share a building.
        return !Same(main.Title, other.Title) && !Same(main.Venue, other.Venue) &&
            site.KilometresTo(other.Latitude, other.Longitude) >= .1;
    }

    public static FamilyBackup? Find(FamilyResult result, DateTimeOffset now, int switchMinutes,
        Func<Listing, bool>? hasRoute = null)
    {
        if (switchMinutes is < 0 or > 240) throw new ArgumentOutOfRangeException(nameof(switchMinutes));
        if (result.Options.Length < 2) return null;
        var zone = TimeZoneInfo.FindSystemTimeZoneById(result.Zone);
        var main = result.Options[0];
        var decision = Departure(main, zone);
        var ready = decision.AddMinutes(switchMinutes);
        var site = new Place(main.Event.Latitude, main.Event.Longitude, result.Zone);
        for (var i = 1; i < result.Options.Length; i++)
        {
            var alternative = result.Options[i];
            var item = alternative.Event;
            var leave = Departure(alternative, zone);
            if (leave < ready || item.RegistrationClosed(ready) || !Checked(alternative, now) ||
                !Different(main.Event, item, site) || hasRoute?.Invoke(item) == false) continue;
            return new(i + 1, alternative, decision, leave);
        }
        return null;
    }

    // A separate option for planning ahead. The family would need to
    // choose the earlier outing first and keep the original favourite in
    // reserve. It is never a rescue after the original departure time.
    public static EarlierChoice? FindEarlier(FamilyResult result, DateTimeOffset now, int switchMinutes,
        Func<Listing, bool>? hasRoute = null)
    {
        if (switchMinutes is < 0 or > 240) throw new ArgumentOutOfRangeException(nameof(switchMinutes));
        if (result.Options.Length < 2) return null;
        var primary = result.Options[0];
        var main = primary.Event;
        if (!Checked(primary, now) || hasRoute?.Invoke(main) == false) return null;
        var zone = TimeZoneInfo.FindSystemTimeZoneById(result.Zone);
        var later = Departure(primary, zone);
        var site = new Place(main.Latitude, main.Longitude, result.Zone);
        for (var i = 1; i < result.Options.Length; i++)
        {
            var option = result.Options[i];
            var item = option.Event;
            var leave = Departure(option, zone);
            if (leave < now.AddDays(1) || leave.Date >= later.Date || leave.AddMinutes(switchMinutes) > later ||
                main.RegistrationClosed(leave.AddMinutes(switchMinutes)) || item.RegistrationClosed(now) ||
                !Checked(option, now) || !Different(main, item, site) || hasRoute?.Invoke(item) == false ||
                !option.Interests.SequenceEqual(primary.Interests) || Travel(option) > Travel(primary) + 4 ||
                item.Price == null || item.Price != main.Price || item.DonationRequested != main.DonationRequested ||
                item.MinAge != main.MinAge || item.MaxAge != main.MaxAge || item.BirthToMonths != main.BirthToMonths ||
                item.ChildRequired != main.ChildRequired || option.Supervision != primary.Supervision ||
                item.Facility?.ConfirmedIndoor != main.Facility?.ConfirmedIndoor) continue;
            return new(i + 1, option, leave, later);
        }
        return null;
    }
}
