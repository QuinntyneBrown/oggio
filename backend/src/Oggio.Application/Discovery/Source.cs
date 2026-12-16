using Oggio.Domain;

namespace Oggio.Application.Discovery;

public record Source(string Region, string Format, Uri Url, string Zone, bool Approved, string Terms, Dictionary<string, Venue> Venues)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Managed { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Credit { get; init; }

    public string? DetailPath { get; init; }
    // Structured guides can publish a complete programme in one document.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool SinglePage { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ConfirmStarts { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CardCalendar? DayCards { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? CategoryPath { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Uri? EventMenu { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string[]? DetailSuffixes { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CalendarGuide? Guide { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Uri? AccompaniedTeamGames { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Uri? BookingPath { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ProgrammePolicy[]? Programmes { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public FacilityGuide? Facilities { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IndoorDirectory? IndoorLocations { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SeriesPolicy? Series { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SupervisionPolicy? PoolSupervision { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public WeeklyGuide? Weekly { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ServiceNotice? Notices { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? HolidayProvince { get; init; }
    // The address this calendar was saved under before its request changed. The saved
    // calendar stays in use until the first refresh from the new address.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Uri? Formerly { get; init; }
    public VenueBounds? NewVenues { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ActivityScope? Activities { get; init; }
    // Set by the reader for a single request. The registry cannot supply it.
    [System.Text.Json.Serialization.JsonIgnore]
    public Submission? Post { get; init; }

    public const double CoordinateTolerance = 0.002;

    public bool AcceptsLocation(string name, double latitude, double longitude) =>
        Venues.TryGetValue(name, out var known)
            ? Math.Abs(known.Latitude - latitude) <= CoordinateTolerance && Math.Abs(known.Longitude - longitude) <= CoordinateTolerance
            : NewVenues?.Contains(latitude, longitude) == true;
}

// A weekly programme needs its own label and a reviewed centre page.
// Omit holiday dates when the regular timetable may not apply.
public record WeeklyGuide(string Heading, string Province, Uri Centre);

// A public bulletin can report service changes for multiple venues.
// It can only remove overlapping sessions from the primary calendar.
public record ServiceNotice(Uri Url, string ArticlePath, string Topic, string Terms, bool Approved,
    Dictionary<string, string> VenueAliases);
public record ServiceBulletin(Uri Url, DateTimeOffset Published);

public interface IClosureReader
{
    ServiceBulletin? Bulletin(ServiceNotice policy, string feed, DateTimeOffset now);
    VenueClosure[] Closures(Source source, ServiceBulletin bulletin, string html);
}

// The publisher's own filter identifiers for one reviewed part of a
// registration catalogue, such as drop-in programmes run by the library.
public record ActivityScope(string[] Types, string[] Departments);

// A search the publisher only answers as a posted form.
public record Submission(string Body, string PageInfo);

// A provider-wide rule for a particular audience and programme category.
// No event IDs, dates or individual session overrides.
public record ProgrammePolicy(string Category, string Audience, int MinAge, int MaxAge,
    Uri Evidence, string? Qualifier = null, string? Activity = null, bool Free = false)
{
    // Only for a provider's otherwise unnamed drop-ins. A session that
    // names an activity must supply its own evidence for that subject.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? DropInTopic { get; init; }

    // A programme can promise free admission while dividing participants
    // into different age groups by time slot or venue.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool RequireSessionAges { get; init; }

    // A branch can set a narrower minimum than the shared directory.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Venue { get; init; }
}

// An optional inventory and service notices covering many locations at once.
public record FacilityGuide(Uri Indoor, Uri Notices, Uri Page, bool Approved, string Terms);

// One operator directory can cover several public activity boards.
public record IndoorDirectory(Uri Url, string DetailPath, string Terms, bool Approved);

// Category priority only controls which detail pages get checked first.
// General visitor admission applies only at the explicitly reviewed venues.
public record SeriesPolicy(string[] Priority, Dictionary<string, Uri> FamilyAdmission)
{
    // Some organisers feature individual classes on the front page. The
    // ticket calendar can omit the location and ages shown in that section.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool FeaturedClasses { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ProgrammeGuide? Schedule { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CompanionCalendar? Companion { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AppointmentBoard? Appointments { get; init; }
}

// Public opening windows for a specific venue on a multi-venue calendar.
public record AppointmentBoard(Uri Url, string Terms, bool Approved, string Venue, string Street, string City,
    string PublishedAddress)
{
    // Only extend a plain event slug by one ISO local date segment.
    public static bool Occurrence(string path, out DateOnly day)
    {
        day = default;
        return path.Split('/') is [var slug, { Length: 10 } date] && slug.Length is > 0 and <= 180 &&
            slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') &&
            DateOnly.TryParseExact(date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out day);
    }
}

// A second public calendar can confirm a class inside a broader event.
// Never follow an arbitrary registration link supplied in an event description.
public record CompanionCalendar(Uri Url, string DetailPath, string Terms, bool Approved);

// A public guide can corroborate individual starts inside a programme's
// advertised hours. Calendar is an identity check only and is never fetched.
public record ProgrammeGuide(Uri Url, string Terms, bool Approved, Uri Calendar, string Topic);

public record VenueBounds(double South, double North, double West, double East)
{
    public bool Valid => South >= -90 && North <= 90 && South < North && North - South <= 1 &&
        West >= -180 && East <= 180 && West < East && East - West <= 1;
    public bool Contains(double latitude, double longitude) =>
        Valid && latitude >= South && latitude <= North && longitude >= West && longitude <= East;
}

// A reviewed guide can point to an organiser's events. Its copy never supplies
// dates, prices or attendance rules to a listing.
public record CalendarGuide(Uri Url, string Terms, bool Approved, string ArticlePrefix)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public VenueCalendar? VenueCalendar { get; init; }
}

// A reviewed venue can point to a newer detail route for the same scheduled
// visit. Never rewrite a slug or try arbitrary query strings from a guide.
public record VenueCalendar(string Venue, string Street, Uri Url, string DetailPath);

public interface IVenueCalendarReader
{
    bool ReferencesVenue(CalendarLink[] links, DateOnly first);
    CalendarLink[] Resolve(Source source, CalendarLink[] links, string html, DateOnly first);
}

public record CalendarLink(Uri Url, DateOnly? Day, bool Series)
{
    public PublishedStart? Slot { get; init; }
    public DatedCard? DateHint { get; init; }
    public string? MenuTitle { get; init; }

    // Include all evidence the reader uses, excluding transient priority.
    public virtual object Evidence() => this;

    // A bare link, menu title or date hint cannot corroborate a schedule.
    public virtual bool PublishesSchedule() => Slot != null && DateHint == null;

    // An empty result may be revisited less often only if the index itself
    // rules out a near date. A broad season or date hint cannot establish it.
    public virtual bool CanPauseEmpty(DateTimeOffset localCutoff) =>
        !Series && Day != null && PublishesSchedule() && Slot is { Title.Length: > 0 } slot && slot.Start > localCutoff;

    // Detail pages that name a single date can be selected within a rolling
    // horizon, even when only the detail itself supplies the performance time.
    public virtual bool InWindow(DateOnly first) => true;

    public virtual bool Matches(Listing item) => (Slot == null || Slot.Matches(item)) &&
        (DateHint == null || DateHint.Matches(item, Day)) &&
        (MenuTitle == null || MenuTitle.Equals(item.Title, StringComparison.OrdinalIgnoreCase) ||
            $"{item.Start.Year} {MenuTitle}".Equals(item.Title, StringComparison.OrdinalIgnoreCase));

    public int Priority(DateOnly first) => Day switch
    {
        { } day when day.DayNumber - first.DayNumber is >= 0 and < 30 => 0,
        _ when Series => 1,
        null => 2,
        { } day when day > first => 3,
        _ => 4
    };
}

public record PublishedStart(string Title, DateTimeOffset Start, DateTimeOffset? End = null,
    string? Venue = null, bool? Free = null)
{
    public bool Matches(Listing item) => Start == item.Start && Title.Equals(item.Title, StringComparison.OrdinalIgnoreCase) &&
        (End == null || !item.UnknownEnd && End == item.End) &&
        (Venue == null || Venue == item.Venue) && (Free == null || Free == (item.Price == 0));
}

public interface ICalendarIndex
{
    CalendarLink[] Details(Source source, string html, Uri? origin = null);
    Uri? Article(CalendarGuide guide, string html);
    Uri? Category(Source source, string html, DateOnly first);
}

public interface ISessionNavigation
{
    Uri? NextSession(Source page, string html, string title);
}
