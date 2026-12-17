namespace Oggio.Domain;

public record OriginalOccurrence(string Title, DateTimeOffset Start, string Venue);

public record Listing(string Title, DateTimeOffset Start, DateTimeOffset End, string Venue, double Latitude,
    double Longitude, string Url, decimal? Price, int MinAge, int MaxAge, string[] Interests,
    DateTimeOffset? VerifiedAt, int Sources = 1, bool UnknownEnd = false, string? ImagePath = null,
    string? Category = null, string? Audience = null, bool ChildRequired = false, string? Provider = null)
{
    // A publisher corrected the same occurrence. This stays inside the stored snapshot.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public OriginalOccurrence? OriginalOccurrence { get; init; }

    // When a later read first found this occurrence. A source's first read leaves it empty (L2-141).
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? FirstSeen { get; init; }

    // Temporary publisher labels. Only matched catalog interests survive verification.
    [System.Text.Json.Serialization.JsonIgnore]
    public string[] Tags { get; init; } = [];

    // Keep the published upper limit when a group starts at birth. The
    // eligibility bounds above still refer to complete years of age.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? BirthToMonths { get; init; }

    // The published programme can include several activities or a
    // reception. Its window never establishes an individual finish.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ProgrammeWindow? ProgrammeWindow { get; init; }

    // A record's last change is distinct from the generation time of a
    // whole feed and from our own download and schedule checks.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? PublisherUpdatedAt { get; init; }

    public bool NeedsAvailabilityCheck(DateTimeOffset now) =>
        PublisherUpdatedAt is { } changed && !Verification.Fresh(changed, now);

    // Some feeds name a branch without the city used in the display name.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? PublisherVenue { get; init; }

    // A venue-wide schedule is a navigation aid only. It cannot identify
    // an occurrence or count as an independent confirmation.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? VenueCalendarUrl { get; init; }

    // A corroborated event-specific link to a reviewed organizer. The
    // publisher's URL remains the source for scheduling and revalidation.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? OrganizerUrl { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SourceEvidence? Corroboration { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ScheduleConflict? StartConflict { get; init; }

    // Retain the source record for review when the wider schedule indicates
    // reduced hours. A repeated sighting alone cannot resolve these doubts.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool HoursUncertain { get; init; }

    // A future start does not mean required registration is still open.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? RegisterBy { get; init; }

    public bool RegistrationClosed(DateTimeOffset now) => RegisterBy <= now;

    // A published base price or range is useful for planning but does not
    // establish a flat admission charge or the total for a household.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TicketQuote? TicketQuote { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool DonationRequested { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public FacilityCheck? Facility { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SupervisionPolicy? Supervision { get; init; }

    // When a linked source's page was last read, and when that reading's audience expires. An export
    // carries them so a copy keeps the original evidence without the publisher's fetch state.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? DetailCheckedAt { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? AudienceUntil { get; init; }

    public bool FitsAges(int[] ages) => ages.Length == 0
        ? !ChildRequired
        : ages.All(age => age >= MinAge && age <= MaxAge);
}

public record FacilityCheck(string Page, bool ConfirmedIndoor, Notice Status, DateTimeOffset? CheckedAt);

public record ScheduleConflict(string Page, DateTimeOffset OtherStart);
public record ProgrammeWindow(DateTimeOffset Start, DateTimeOffset End);

// Preserve the primary source's heading when a second listing confirms
// a more specific title, fee, age group or session within the event.
public record SourceEvidence(string Page, string PublisherTitle);

public record TicketQuote(decimal Minimum, decimal? Maximum, string? Extras);

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<Notice>))]
public enum Notice { Unknown, NoneListed, Alert, ClosureReported, SiteNotice }
