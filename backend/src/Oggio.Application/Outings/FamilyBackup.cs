using System.Globalization;
using Oggio.Domain;

namespace Oggio.Application.Outings;

// A change of plans while still at home. This uses the same eligible list
// as the main search, including any departure and return constraints.
public record FamilyBackup(int Rank, FamilyOption Option, DateTimeOffset DecisionAt, DateTimeOffset LeaveBy)
{
    public static FamilyBackup? Find(FamilyResult result, DateTimeOffset now, int switchMinutes,
        Func<Listing, bool>? hasRoute = null)
    {
        if (switchMinutes is < 0 or > 240) throw new ArgumentOutOfRangeException(nameof(switchMinutes));
        if (result.Options.Length < 2) return null;
        var zone = TimeZoneInfo.FindSystemTimeZoneById(result.Zone);
        DateTimeOffset Leave(FamilyOption o) => TimeZoneInfo.ConvertTime(
            o.Trip?.LeaveBy ?? o.Event.Start.AddMinutes(-o.Minutes), zone);
        var main = result.Options[0];
        var decision = Leave(main);
        var ready = decision.AddMinutes(switchMinutes);
        var site = new Place(main.Event.Latitude, main.Event.Longitude, result.Zone);
        static bool Same(string a, string b) => CultureInfo.InvariantCulture.CompareInfo.Compare(a, b,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreSymbols) == 0;

        for (var i = 1; i < result.Options.Length; i++)
        {
            var alternative = result.Options[i];
            var item = alternative.Event;
            if (Leave(alternative) < ready || item.RegistrationClosed(ready) || alternative.EarlierPart != null ||
                item.UnknownEnd || item.HoursUncertain || item.StartConflict != null || item.NeedsAvailabilityCheck(now) ||
                item.VerifiedAt is not { } at || !Verification.Fresh(at, now) ||
                item.Facility is { Status: not Notice.NoneListed }) continue;
            // A library and a pool can have different names but share a building.
            if (Same(main.Event.Title, item.Title) || Same(main.Event.Venue, item.Venue) ||
                site.KilometresTo(item.Latitude, item.Longitude) < .1 || hasRoute?.Invoke(item) == false) continue;
            return new(i + 1, alternative, decision, Leave(alternative));
        }
        return null;
    }
}
