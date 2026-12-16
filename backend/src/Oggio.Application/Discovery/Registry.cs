using System.Text.Json;
using System.Text.Json.Serialization;

namespace Oggio.Application.Discovery;

// Optional reference tables for local trip planning. These can never be
// scheduled or published as event feeds, including on a local refresh.
public record SchoolCalendar(string Region, Uri Url, bool Approved, string Terms, string Credit,
    string Heading, int FirstMonth, int LastMonth, int MinAge);

public sealed record Registry(Source[] Sources)
{
    public SchoolCalendar[] SchoolCalendars { get; init; } = [];

    public static Registry Load(bool includeLocal = false)
    {
        using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "sources.json"));
        var registry = Read(file);
        return includeLocal ? registry : new(registry.Sources.Where(s => !s.Format.StartsWith("local-", StringComparison.Ordinal)).ToArray());
    }

    public static Registry Read(Stream json)
    {
        // The configuration binder can silently drop a source with an empty venues object.
        var registry = JsonSerializer.Deserialize<Registry>(json, new JsonSerializerOptions
        {
            RespectRequiredConstructorParameters = true,
            RespectNullableAnnotations = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        });
        if (registry is not { Sources.Length: > 0, SchoolCalendars: not null } || !registry.Sources.All(Valid) ||
            !registry.SchoolCalendars.All(ValidSchool) || registry.SchoolCalendars.Select(s => s.Region)
                .Distinct(StringComparer.OrdinalIgnoreCase).Count() != registry.SchoolCalendars.Length ||
            registry.Sources.DistinctBy(s => s.Url.AbsoluteUri).Count() != registry.Sources.Length ||
            // A former address belongs to one source and is no longer anyone's current address.
            registry.Sources.SelectMany(s => s.Formerly == null ? [s.Url] : new[] { s.Url, s.Formerly })
                .GroupBy(url => url.AbsoluteUri).Any(group => group.Count() > 1))
            throw new InvalidDataException("Invalid or duplicate calendar source.");
        return registry;
    }

    private static bool ValidSchool(SchoolCalendar? school) =>
        school is { FirstMonth: >= 3 and <= 12, LastMonth: >= 1, MinAge: >= 0 and <= 17 } &&
        school.LastMonth < school.FirstMonth - 1 && !string.IsNullOrWhiteSpace(school.Region) &&
        !string.IsNullOrWhiteSpace(school.Heading) && !string.IsNullOrWhiteSpace(school.Credit) &&
        Public(school.Url) && school.Url.Query.Length == 0 &&
        Uri.TryCreate(school.Terms, UriKind.Absolute, out var agreement) && Public(agreement);

    private static bool Valid(Source? source) =>
        source is { Url: { IsAbsoluteUri: true, Scheme: "https", IsLoopback: false, UserInfo.Length: 0, Fragment.Length: 0 } } &&
        // Only the request may change. Another path or publisher is a different calendar.
        (source.Formerly == null || source.Formerly.IsAbsoluteUri &&
            source.Formerly.GetLeftPart(UriPartial.Path) == source.Url.GetLeftPart(UriPartial.Path)) &&
        source.Format is "rss" or "ical" or "library-ical" or "jsonld" or "toronto-drop-in" or "toronto-library" or
            "613cal" or "shared-events" or "artsdata" or "local-program" or "local-venue" or "local-schema" or
            "local-drop-in" or "local-timetable" or "local-imis" or "local-kakiout" or "local-weekly" or "local-roundup" or "local-news" or
            "local-classes" or "local-daily" or "local-month" or "local-centre" or "local-accordion" or "local-season" or "local-activenet" &&
        ValidActivities(source) &&
        (!source.SinglePage || source.DetailPath == null && Public(source.Url) &&
            (source.Format == "local-schema" || source.Format == "local-venue" && source.AccompaniedTeamGames != null &&
                source.Url.Query.Length == 0 && source.Url.AbsolutePath.Split('/') is ["", "event-type", var sport, ""] &&
                sport.Length is > 1 and <= 64 && sport.All(c => char.IsAsciiLetter(c) || c == '-'))) &&
        (source.Format == "local-accordion"
            ? Public(source.Url) && source.Url.Query.Length == 0 && source.Venues.Count > 0 &&
                (source.DetailPath == null || source.DetailSuffixes == null && source.Venues.Count == 1 &&
                    source.Venues.Values.Single()?.Street != null) &&
                source.Credit is { Length: > 0 and <= 100 } credit && credit == credit.Trim() &&
                !credit.Any(char.IsControl) && source.Venues.Keys.All(k => k.Length is > 0 and <= 120)
            : source.Credit == null) &&
        (source.HolidayProvince == null || source.Format == "toronto-library" && source.HolidayProvince == "ON") &&
        (source.Notices == null || source.Format == "local-program" && source.DetailPath != null &&
            source.Venues.Count > 0 && source.Notices is { Topic.Length: > 2 and <= 64 } notice &&
            notice.Topic.All(c => char.IsAsciiLetter(c) || c == ' ') && notice.Topic == notice.Topic.Trim() &&
            ValidSupplement(notice.Url, notice.ArticlePath, notice.Terms) &&
            notice.VenueAliases is { Count: <= 64 } && notice.VenueAliases.All(a => a.Key.Length is > 1 and <= 120 &&
                !source.Venues.ContainsKey(a.Key) && a.Value != null && source.Venues.ContainsKey(a.Value))) &&
        (source.Format != "local-daily" || Public(source.Url) && source.Url.Query.Length == 0 &&
            source.Venues.Count == 1 && source.Venues.Single() is { Key.Length: > 0 and <= 120, Value.Street: not null }) &&
        (source.Format != "local-news" || Public(source.Url) && source.Url.Query == "?format=rss" &&
            source.Url.AbsolutePath.Trim('/').Length > 1 && source.Venues.Count > 0 &&
            source.Venues.All(v => v.Key.Length is >= 3 and <= 120 && v.Key == v.Key.Trim() &&
                v.Key.Any(char.IsLetter) && !v.Key.Any(char.IsControl) &&
                (v.Value?.Name == null || !string.IsNullOrWhiteSpace(v.Value.Name)))) &&
        (source.Format != "local-roundup" || Public(source.Url) && source.Url.Query.Length == 0 &&
            source.Url.AbsolutePath.Length > 1 && source.Venues.Count > 0 &&
            source.Venues.All(v => v.Key is { Length: > 0 and <= 240 } && v.Key.Any(char.IsAsciiDigit) &&
                !string.IsNullOrWhiteSpace(v.Value?.Name))) &&
        ValidWeek(source) &&
        ValidDetails(source) && ValidProgrammes(source) && ValidFacilities(source) && ValidSeries(source) && ValidPool(source) &&
        (source.Format != "local-kakiout" || Public(source.Url) && source.Url.AbsolutePath == "/api/v1/events" &&
            source.Url.Query is { Length: > 6 and <= 72 } query && query.StartsWith("?city=", StringComparison.Ordinal) &&
            query[6..].All(c => char.IsAsciiLetterOrDigit(c) || c == '-') &&
            (source.Venues.Count > 0 || source.NewVenues != null)) &&
        (source.AccompaniedTeamGames == null || source.Format == "local-venue" &&
            source.DetailPath == null && source.NewVenues == null && source.Venues.Count == 1 &&
            source.AccompaniedTeamGames is { IsAbsoluteUri: true, Scheme: "https", IsDefaultPort: true,
                UserInfo.Length: 0, Query.Length: 0, Fragment.Length: 0, AbsolutePath.Length: > 1 } policy &&
            policy.IdnHost == source.Url.IdnHost) &&
        (source.NewVenues == null || source.Format is ("local-venue" or "local-schema" or "local-kakiout" or "local-month") && source.NewVenues.Valid) &&
        TimeZoneInfo.TryFindSystemTimeZoneById(source.Zone, out _) && !string.IsNullOrWhiteSpace(source.Region) &&
        Uri.TryCreate(source.Terms, UriKind.Absolute, out var terms) && terms.Scheme == "https" &&
        source.Venues.Values.All(point => point is { Latitude: >= -90 and <= 90, Longitude: >= -180 and <= 180 } &&
            (point.BranchCode == null || source.Format == "toronto-library" && Venue.ValidCode(point.BranchCode)) &&
            (point.Street == null || (source.Format is "local-drop-in" or "local-weekly" or "local-classes" or "local-daily" or "local-centre" ||
                    source.Format == "local-season" || source.Format == "local-accordion" && source.DetailPath != null ||
                    source.Format == "local-schema" && source.DetailPath == null && Public(source.Url)) &&
                point.Street.Length is >= 3 and <= 120 &&
                point.Street.Trim() == point.Street && point.Street.Any(char.IsLetter) &&
                point.Street.Any(char.IsAsciiDigit) && !point.Street.Any(char.IsControl))) &&
        source.Venues.Values.Where(v => v.BranchCode != null).GroupBy(v => v.BranchCode).All(g => g.Count() == 1);

    private static bool Public(Uri? url) => url is { IsAbsoluteUri: true, Scheme: "https", IsDefaultPort: true,
        IsLoopback: false, HostNameType: UriHostNameType.Dns, UserInfo.Length: 0, Fragment.Length: 0 };

    private static bool ValidWeek(Source source) => source.Format != "local-weekly"
        ? source.Weekly == null
        : source.Weekly is { Heading.Length: > 0 and <= 120, Province: "ON" } guide &&
            !string.IsNullOrWhiteSpace(guide.Heading) && Public(guide.Centre) && guide.Centre.Query.Length == 0 &&
            source.Venues.Count == 1 && source.Venues.Single() is { Key.Length: > 0, Value.Street: not null } &&
            Public(source.Url) && source.Url.AbsolutePath == "/classes/week/" &&
            source.Url.Query is { Length: > 0 and <= 150 } query && query[1..].Split('&') is
                [var activity, "embedded=1", var club] && PositiveId(activity, "event_type=") &&
            PositiveId(club, "pref_club=");

    private static bool PositiveId(string field, string prefix) =>
        field.StartsWith(prefix, StringComparison.Ordinal) && field.Length > prefix.Length &&
        field.Length <= prefix.Length + 10 && field[prefix.Length] != '0' && field[prefix.Length..].All(char.IsAsciiDigit);

    private static bool ValidActivities(Source source)
    {
        static bool Ids(string[]? ids) => ids is { Length: > 0 and <= 8 } && ids.Distinct().Count() == ids.Length &&
            ids.All(id => id is { Length: > 0 and <= 6 } && id.All(char.IsAsciiDigit));
        if (source.Format != "local-activenet") return source.Activities == null;
        return Public(source.Url) && source.Url.Query == "?locale=en-US" && source.Url.AbsolutePath.Length > 22 &&
            source.Url.AbsolutePath.EndsWith("/rest/activities/list", StringComparison.Ordinal) &&
            source.Venues.Count > 0 && source.Activities is { } scope && Ids(scope.Types) && Ids(scope.Departments);
    }

    private static bool ValidPool(Source source)
    {
        if (source.PoolSupervision is not { } policy) return true;
        if (source.Format is not ("toronto-drop-in" or "local-drop-in") || !Public(policy.Evidence) ||
            policy.Bands is not { Length: > 0 and <= 18 }) return false;
        var last = -1;
        foreach (var band in policy.Bands)
        {
            if (band == null || band.ThroughAge <= last || band.ThroughAge > 17 ||
                band.ChildrenPerCaregiver is < 1 or > 32) return false;
            last = band.ThroughAge;
        }
        return true;
    }

    private static bool ValidSupplement(Uri url, string path, string policy, bool directory = false) =>
        Public(url) && url.Query.Length == 0 && url.AbsolutePath.Trim('/').Length > 1 &&
        path is { Length: >= 3 and <= 96 } && path.StartsWith('/') && path.EndsWith('/') &&
        path[1..^1].Split('/').All(part => part.Length > 0 && part.All(c => char.IsAsciiLetterOrDigit(c) || c == '-')) &&
        (directory ? url.AbsolutePath == path : !url.AbsolutePath.StartsWith(path, StringComparison.Ordinal)) &&
        Uri.TryCreate(policy, UriKind.Absolute, out var terms) && Public(terms) && terms.IdnHost == url.IdnHost;

    private static bool ValidSeries(Source source)
    {
        if (source.Series is not { } rules)
            return source.Format is not ("local-timetable" or "local-imis" or "local-classes" or "local-month" or "local-season");
        if (source.Format == "local-season")
        {
            // A single season, one current production and one public directory.
            // The booking prefix is compared only and is never a fetch target.
            return Public(source.Url) && source.Url.Query.Length == 0 && source.Url.AbsolutePath.Length > 1 &&
                source.DetailPath != null && source.DetailSuffixes == null && source.Guide == null &&
                source.Venues is { Count: 1 } && source.Venues.Single() is { Key.Length: >= 3 and <= 120, Value.Street: not null } &&
                rules is { FamilyAdmission.Count: 0, Schedule: null, Appointments: null, FeaturedClasses: false,
                    Priority: [var current], Companion: { Approved: true } directory } &&
                current is { Length: >= 3 and <= 60 } && current.All(c => char.IsAsciiLetter(c) || c == '-') &&
                directory.Url != null && ValidSupplement(directory.Url, directory.DetailPath, directory.Terms, directory: true) &&
                directory.Url.IdnHost != source.Url.IdnHost && source.BookingPath is { } office &&
                office.IdnHost != source.Url.IdnHost && office.IdnHost != directory.Url.IdnHost;
        }
        if (source.Format == "local-month" && (source.Url.Query.Length != 0 ||
            source.Url.AbsolutePath != source.DetailPath + "month/" || source.NewVenues == null)) return false;
        if (rules.Appointments is { } board && (source.Format != "local-month" ||
            !Public(board.Url) || board.Url.Query.Length != 0 || board.Url.IdnHost == source.Url.IdnHost ||
            !board.Url.AbsolutePath.EndsWith("/Events_Calendar.aspx", StringComparison.Ordinal) ||
            !Uri.TryCreate(board.Terms, UriKind.Absolute, out var terms) || !Public(terms) ||
            board.Venue is not { Length: > 2 and <= 240 } || board.Street is not { Length: > 2 and <= 160 } ||
            board.City is not { Length: > 1 and <= 80 } || !board.Street.Any(char.IsAsciiDigit) ||
            board.PublishedAddress is not { Length: >= 5 and <= 240 } ||
            !board.PublishedAddress.Contains(board.City, StringComparison.OrdinalIgnoreCase) ||
            !board.PublishedAddress.Any(char.IsAsciiDigit) ||
            new[] { board.Venue, board.Street, board.City, board.PublishedAddress }
                .Any(s => s.Trim() != s || s.Any(char.IsControl)))) return false;
        if (rules.Companion is { } companion && (source.Format != "local-month" &&
            !(source.Format == "local-venue" && rules.FamilyAdmission is { Count: > 0 }) ||
            !ValidSupplement(companion.Url, companion.DetailPath, companion.Terms) ||
            companion.Url.IdnHost == source.Url.IdnHost)) return false;
        if (rules.FeaturedClasses && (source.Format != "local-classes" || !Public(source.Url) ||
            source.DetailPath is not { Length: > 2 } || source.Url.AbsolutePath.StartsWith(source.DetailPath, StringComparison.Ordinal) ||
            source.Venues.Keys.Any(key => key.Length is < 4 or > 240 || key.Trim() != key || key.Any(char.IsControl)))) return false;
        if (source.Format == "local-classes" && (source.Url.Query.Length != 0 ||
            !rules.FeaturedClasses && source.DetailPath != source.Url.AbsolutePath.TrimEnd('/') + "/" ||
            source.Venues.Any(pair => string.IsNullOrWhiteSpace(pair.Key) || pair.Value?.Street == null))) return false;
        if (rules.Schedule is { } schedule && (source.Format != "local-venue" || !Public(schedule.Url) ||
            schedule.Url.Query.Length > 0 || schedule.Url.AbsolutePath.Trim('/').Length < 2 ||
            !Public(schedule.Calendar) || schedule.Calendar.Query.Length > 0 ||
            schedule.Calendar.AbsolutePath.Trim('/').Length < 2 ||
            schedule.Topic is not { Length: > 2 and <= 32 } || !schedule.Topic.All(char.IsAsciiLetter) ||
            !Uri.TryCreate(schedule.Terms, UriKind.Absolute, out var agreement) || !Public(agreement))) return false;
        if (source.Format == "local-imis" && (source.Url.Query.Length != 0 ||
            !source.Url.AbsolutePath.EndsWith("/Events_List.aspx", StringComparison.Ordinal) ||
            source.Venues.Any(pair => string.IsNullOrWhiteSpace(pair.Value?.Name) ||
                pair.Key.Length is < 4 or > 240))) return false;
        return (source.Format == "local-venue" || source.Format == "local-month" && rules.FamilyAdmission is { Count: 0 } ||
                source.Format is ("local-timetable" or "local-imis" or "local-classes") &&
                rules.FamilyAdmission is { Count: 0 } && source.Venues.Count > 0) &&
            source.DetailPath != null && source.DetailSuffixes == null &&
            source.Guide == null && rules.Priority is { Length: > 0 and <= 24 } &&
            rules.Priority.Distinct().Count() == rules.Priority.Length &&
            rules.Priority.All(tag => tag is { Length: > 0 and <= 64 } &&
                tag.All(c => char.IsAsciiLetterOrDigit(c) || c == '-')) &&
            rules.FamilyAdmission is { Count: <= 64 } && rules.FamilyAdmission.All(pair =>
                source.Venues.ContainsKey(pair.Key) && Public(pair.Value) && pair.Value.Query.Length == 0);
    }

    private static bool ValidFacilities(Source source)
    {
        if (source.IndoorLocations is { } directory)
            return source.Format == "local-drop-in" && source.Facilities == null &&
                ValidSupplement(directory.Url, directory.DetailPath, directory.Terms) && directory.Url != source.Url &&
                source.Venues.Count > 0 && source.Venues.Values.All(v => v?.Street != null) &&
                source.Programmes?.Any(p => p.Evidence.IdnHost == directory.Url.IdnHost &&
                    p is { Category: "swim", Activity: "Swim" } or { Category: "skate", Activity: "Skate" }) == true;
        if (source.Facilities is not { } guide) return true;
        return source.Format == "toronto-drop-in" && Public(guide.Indoor) && Public(guide.Notices) &&
            Public(guide.Page) && guide.Page.IdnHost == guide.Notices.IdnHost &&
            guide.Indoor.GetLeftPart(UriPartial.Path) == source.Url.GetLeftPart(UriPartial.Path) &&
            Uri.TryCreate(guide.Terms, UriKind.Absolute, out var terms) && Public(terms);
    }

    private static bool ValidProgrammes(Source source)
    {
        static bool CityProgramme(ProgrammePolicy rule)
        {
            if (rule.Free || rule.RequireSessionAges) return false;
            if (rule.Activity != null)
            {
                // These describe programme types. The schedule must still
                // publish its own ages and admission stays a separate check.
                if (rule.Qualifier != null && !Words(rule.Qualifier)) return false;
                if (rule.Activity.StartsWith("Leisure Swim", StringComparison.Ordinal) && rule.Category != "swim" ||
                    rule.Activity.StartsWith("Leisure Skate", StringComparison.Ordinal) && rule.Category != "skate" ||
                    rule.Activity.StartsWith("Shinny", StringComparison.Ordinal)) return false;
                return rule is
                    { Category: "swim", Activity: "Leisure Swim", Qualifier: not null, Audience: "All ages", MinAge: 0, MaxAge: 120 } or
                    { Category: "skate", Activity: "Leisure Skate", Qualifier: not null, Audience: "All ages", MinAge: 0, MaxAge: 120 } or
                    { Category: "dance" or "movies", Audience: "Youth", MinAge: >= 13, MaxAge: <= 24 } or
                    { Category: "dance", Audience: "Fitness", MinAge: >= 13, MaxAge: 120 };
            }
            return rule.Qualifier == null && rule is
                { Category: "swim", Audience: "Preschool", MinAge: 0, MaxAge: <= 5 } or
                { Category: "skate", Audience: "Early Years with Caregiver", MinAge: 0, MaxAge: <= 5 } or
                { Category: "skate", Audience: "Child" or "Child with Caregiver", MinAge: >= 6, MaxAge: <= 12 } or
                { Category: "skate", Audience: "Youth", MinAge: >= 13, MaxAge: <= 24 };
        }
        static bool Words(string? text) => text is { Length: > 0 and <= 52 } && text.Trim() == text &&
            text.All(c => char.IsLetter(c) || c == ' ');
        if (source.BookingPath is { } root && (source.Format is not ("local-drop-in" or "local-season") || !Public(root) ||
            root.Query.Length > 0 || root.AbsolutePath.Length < 3 || !root.AbsolutePath.EndsWith('/'))) return false;
        if (source.Format == "local-season") return source.Programmes == null;
        if (source.Format == "local-centre")
            return Public(source.Url) && source.Url.Query.Length == 0 && source.Url.AbsolutePath.Length > 1 &&
                source.Venues.Count == 1 && source.Venues.Single() is { Key.Length: > 0, Value.Street: not null } &&
                source.Programmes is [{ MinAge: 0, MaxAge: >= 1 and <= 17, Free: true, Activity: null,
                    RequireSessionAges: false, Venue: null, DropInTopic: null } visitor] &&
                (visitor.Qualifier == null || Words(visitor.Qualifier)) &&
                Words(visitor.Category) && Words(visitor.Audience) && Public(visitor.Evidence) &&
                visitor.Evidence.IdnHost == source.Url.IdnHost && visitor.Evidence.Query.Length == 0 &&
                visitor.Evidence != source.Url;
        if (source.Programmes is not { } policies) return true;
        var city = source.Format == "toronto-drop-in";
        if (!city && source.BookingPath == null) return false;
        return policies.Length is > 0 and <= 24 && policies.All(p => p != null &&
            Words(p.Category) && Words(p.Audience) && Public(p.Evidence) &&
            (p.DropInTopic == null || source.Format == "local-drop-in" && p.Activity == null &&
                p.Qualifier == p.Audience && Words(p.DropInTopic)) &&
            (p.Venue == null || source.Format == "local-drop-in" && p.Audience == "All ages" &&
                p.MinAge > 0 && !p.Free && p.Venue.Length is > 0 and <= 150 && source.Venues.ContainsKey(p.Venue)) &&
            (city ? CityProgramme(p) : Words(p.Qualifier)) &&
            (source.Format != "local-drop-in" || p.Audience is "Family" or "Kids" ||
                p.Audience == "All ages" && p.Activity != null && !p.RequireSessionAges) &&
            (p.Activity == null || Words(p.Activity)) && p.MinAge is >= 0 and < 18 &&
            p.MaxAge >= p.MinAge && (city || p.MaxAge <= 17 || p.MaxAge == 120)) &&
            policies.DistinctBy(p => (p.Category, p.Audience, p.Qualifier, p.Activity, p.Venue)).Count() == policies.Length &&
            (city || policies.Where(p => p.Audience == "All ages")
                .GroupBy(p => $"{p.Category}/{p.Qualifier} {p.Activity}", StringComparer.OrdinalIgnoreCase)
                .All(g => g.Count() == 1 || g.All(p => p.Venue != null) &&
                    g.DistinctBy(p => p.Venue, StringComparer.OrdinalIgnoreCase).Count() == g.Count())) &&
            (!city || policies.Where(p => p.Activity != null).GroupBy(p => (p.Activity, p.Qualifier)).All(g => g.Count() == 1));
    }

    private static bool ValidDetails(Source source)
    {
        if (source.EventMenu is { } menu && (source.Format != "local-program" || source.DetailPath != "/" ||
            !Public(menu) || menu.IdnHost != source.Url.IdnHost || menu.AbsolutePath.Length < 3 ||
            menu.Query.Length != 0 || menu == source.Url || source.DayCards != null || source.ConfirmStarts ||
            source.Guide != null || source.DetailSuffixes != null)) return false;
        if (source.CategoryPath is { } category && (source.Format != "local-schema" || source.DetailPath == null ||
            source.Guide != null || source.DetailSuffixes != null || category == source.DetailPath ||
            category.Length is < 4 or > 64 || category[0] != '/' || category[^1] != '/' ||
            !category[1..^1].All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))) return false;
        if (source.DayCards is { } cards && (source.Format != "local-program" || source.DetailPath == null ||
            source.Guide != null || source.ConfirmStarts || source.DetailSuffixes != null ||
            cards.AdmissionPages is not { Length: <= 2 } pages || pages.Distinct().Count() != pages.Length ||
            !pages.All(url => Public(url) && url.IdnHost == source.Url.IdnHost && url.Query.Length == 0 &&
                url.AbsolutePath.Length > 1 && url != source.Url &&
                !url.AbsolutePath.StartsWith(source.DetailPath, StringComparison.Ordinal)))) return false;
        if (source.ConfirmStarts && (source.Format != "local-program" || source.DetailPath == null ||
            source.Guide != null || source.DetailSuffixes != null)) return false;
        if (source.DetailPath == null) return source.DetailSuffixes == null && source.Guide == null;
        if (source.Format is not ("local-program" or "local-venue" or "local-schema" or "local-timetable" or "local-imis" or
            "local-classes" or "local-month" or "local-accordion" or "local-season") ||
            !source.Url.IsDefaultPort || source.Url.HostNameType != UriHostNameType.Dns) return false;
        static bool Slug(string part) => part.Length > 0 && part.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');
        if (source.Guide is { } guide && (guide.Url is not { IsAbsoluteUri: true, Scheme: "https",
                IsDefaultPort: true, IsLoopback: false, HostNameType: UriHostNameType.Dns,
                UserInfo.Length: 0, Query.Length: 0, Fragment.Length: 0 } ||
            !Uri.TryCreate(guide.Terms, UriKind.Absolute, out var terms) || terms.Scheme != "https" ||
            guide.ArticlePrefix is not { Length: >= 6 and <= 160 } prefix || !prefix.StartsWith('/') ||
            !prefix.EndsWith('-') || !prefix[1..].Split('/').All(Slug))) return false;
        if (source.Guide?.VenueCalendar is { } venue &&
            (!source.Guide.Approved || source.Format != "local-program" || !Public(source.Url) ||
            string.IsNullOrWhiteSpace(venue.Venue) || !source.Venues.ContainsKey(venue.Venue) ||
            venue.Street is not { Length: >= 3 and <= 120 } || !venue.Street.Any(char.IsAsciiDigit) ||
            !venue.Street.Any(char.IsLetter) || venue.Street.Trim() != venue.Street || venue.Street.Any(char.IsControl) ||
            !ValidSupplement(venue.Url, venue.DetailPath, source.Terms) || venue.Url.IdnHost != source.Url.IdnHost ||
            venue.Url == source.Url || venue.Url.AbsolutePath.StartsWith(source.DetailPath, StringComparison.Ordinal) ||
            venue.DetailPath == source.DetailPath)) return false;
        if (source.DetailSuffixes?.All(s => s is { Length: >= 4 and <= 64 } && Slug(s)) == false) return false;
        if (source.DetailPath == "/")
            return source.Format == "local-season" || source.DetailSuffixes is { Length: > 0 } || source.EventMenu != null;
        return source.DetailPath is { Length: > 2 and <= 160 } path && path.StartsWith('/') && path.EndsWith('/') &&
            path[1..^1].Split('/').All(Slug);
    }
}
