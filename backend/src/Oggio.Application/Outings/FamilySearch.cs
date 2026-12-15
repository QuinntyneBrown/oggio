using System.Globalization;
using System.Text;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public record SupervisionEstimate(int CaregiversToPlanFor, Uri Evidence);
public record FamilyOption(Listing Event, int Minutes, string[] Interests, string Confidence, SupervisionEstimate? Supervision)
{
    public FamilyTrip? Trip { get; init; }
    public EarlierPart? EarlierPart { get; init; }
}
public record FamilyResult(string Id, string Zone, DateOnly From, DateOnly Through, FamilyOption[] Options)
{
    // Keep both publisher spellings in the full ranking and exact scores.
    // A missing accent should not consume a second slot on a short list
    // when the place, complete interval, price and age range agree.
    public IEnumerable<FamilyOption> Shortlist()
    {
        static string Accentless(string title) => new(title.ToUpperInvariant().Normalize(NormalizationForm.FormD)
            .Where(c => c is < '\u0300' or > '\u036f').ToArray());
        var titles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var slots = new HashSet<(string, string, DateTimeOffset, DateTimeOffset, decimal?, int, int)>();
        var chosen = 0;
        foreach (var option in Options)
        {
            var e = option.Event;
            var title = string.Join(' ', e.Title.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Normalize();
            if (!titles.Add(title)) continue;
            if (!e.UnknownEnd && !slots.Add((Accentless(title), e.Venue.Normalize().ToUpperInvariant(),
                e.Start, e.End, e.Price, e.MinAge, e.MaxAge))) continue;
            yield return option;
            if (++chosen == 3) yield break;
        }
    }
}

public static class FamilySearch
{
    // Reuse one timestamp and one public calendar. A household only exists
    // during evaluation. Even a family with no qualifying activity gets a row.
    public static FamilyResult[] Find(IEnumerable<FamilyQuery> queries, Listing[] listings, ITravel travel,
        DateTimeOffset now, Catalog catalog, int days = 14, FamilyAvailability? availability = null)
    {
        if (days is < 1 or > 30) throw new ArgumentOutOfRangeException(nameof(days));
        var events = SearchTopics.Include(listings, catalog);
        var earlier = EarlierPart.Index(events, now);
        return queries.Select(ForFamily).ToArray();

        FamilyResult ForFamily(FamilyQuery query)
        {
            var answers = new Dictionary<string, string[]>
            {
                ["travel"] = [query.Minutes.ToString(CultureInfo.InvariantCulture)],
                ["cars"] = [query.Walk ? "None" : "One"],
                ["family-interests"] = query.Interests
            };
            for (var i = 0; i < query.Ages.Length; i++)
                answers[$"child{i + 1}-age"] = [query.Ages[i].ToString(CultureInfo.InvariantCulture)];
            var household = new Household(answers, query.Origin);
            var youngest = query.Ages.Length == 0 ? -1 : query.Ages.Min();
            var oldest = query.Ages.Length == 0 ? -1 : query.Ages.Max();
            var zone = TimeZoneInfo.FindSystemTimeZoneById(query.Origin.Zone);
            var from = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
            var planner = availability?.Planner(query, zone, from, from.AddDays(days - 1), now);

            bool Fits(Listing item)
            {
                if (query.Admission == AdmissionPreference.Free && item.Price != 0 ||
                    item.Supervision?.PlanFor(query.Ages) > query.Adults ||
                    !query.Interests.Any(item.Interests.Contains)) return false;
                var local = TimeZoneInfo.ConvertTime(item.Start, zone);
                if (DateOnly.FromDateTime(local.DateTime) == from &&
                    item.Facility?.Status is Notice.Alert or Notice.ClosureReported) return false;
                var time = TimeOnly.FromTimeSpan(local.TimeOfDay);
                return query.Days.Contains(local.DayOfWeek) && time >= query.Earliest && time <= query.Latest;
            }

            // Interests here are ordered alternatives for the whole family.
            // Incidental extra topics should not outweigh a substantially
            // shorter trip or a session designed for the children's ages.
            double Fit(RankedOuting match)
            {
                var item = match.Event;
                var hours = !item.NeedsAvailabilityCheck(now) && item.VerifiedAt is { } at ? (now - at).TotalHours : 168;
                var extra = Math.Min(2, query.Interests.Count(item.Interests.Contains) - 1);
                // A group spanning the children's exact ages is worth one
                // secondary interest. Retain any extra fraction of a year
                // advertised by the organiser without widening eligibility.
                var span = item.MaxAge - item.MinAge;
                var months = item.BirthToMonths is { } limit && limit / 12 == item.MaxAge + 1 ? limit % 12 : 0;
                var ageFit = item.MaxAge < 18 ? 18d / (1 + (span + months / 12d) / 6) : 0;
                if (ageFit > 0 && item.MinAge == youngest && item.MaxAge == oldest) ageFit += 6;
                // Two explicit programme categories are stronger evidence than
                // incidental title words. Never add two bonuses for the same
                // child audience. A refresh must not swamp a short trip.
                var combined = extra > 0 && item.Category?.Split([',', '·', ';'], StringSplitOptions.TrimEntries)
                    .Intersect(query.Interests, StringComparer.OrdinalIgnoreCase).Take(2).Count() == 2;
                var audience = Math.Max(ageFit, item.ChildRequired ? 8 : 0);
                // An indoor site is worth up to one recent schedule check.
                // A much shorter trip can still take priority.
                var indoor = item.Facility?.ConfirmedIndoor == true ? 4 : 0;
                return Ranking.Score(1, match.Minutes, query.Minutes, item.Price, hours,
                    priceWeight: query.Admission == AdmissionPreference.Any ? 1d / 3 : 1,
                    freshnessWeight: 1d / 3) + 6 * extra + (combined ? 6 : 0) + audience + indoor;
            }

            var candidates = events.Where(Fits).ToArray();
            var ranked = Schedule.Options(household, candidates, travel, now, days, catalog)
                .SelectMany(day => day.Eligible)
                .OrderBy(match => Array.IndexOf(query.Interests, match.MatchInterest))
                .ThenBy(match => match.Event.StartConflict != null)
                .ThenByDescending(match => query.Admission == AdmissionPreference.PreferFree && match.Event.Price == 0)
                .ThenBy(match => match.Event.Facility?.Status is Notice.Alert or Notice.ClosureReported or Notice.SiteNotice)
                .ThenBy(match => earlier.ContainsKey(match.Event))
                .ThenByDescending(Fit)
                .ThenBy(match => match.Event.Start)
                .ThenBy(match => match.Event.Title, StringComparer.Ordinal)
                .ThenBy(match => match.Event.Venue, StringComparer.Ordinal)
                .ThenBy(match => match.Event.Url, StringComparer.Ordinal)
                .Select(x => new FamilyOption(x.Event, x.Minutes, query.Interests.Intersect(x.Event.Interests).ToArray(),
                    x.Confidence, x.Event.Supervision is { } rules && rules.PlanFor(query.Ages) is > 0 and var count
                        ? new(count, rules.Evidence) : null)
                {
                    Trip = planner?.Invoke(x),
                    EarlierPart = earlier.GetValueOrDefault(x.Event)
                })
                .Where(option => planner == null || option.Trip != null).ToArray();
            return new(query.Id, query.Origin.Zone, from, from.AddDays(days - 1), ranked);
        }
    }
}
