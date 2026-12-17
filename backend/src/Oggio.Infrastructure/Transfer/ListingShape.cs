using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Infrastructure.Transfer;

internal enum Kind { Text, Link, Time, Number, Decimal, Whole, Flag, Words, Notice, Record, Records }

internal sealed record Field(Kind Kind, bool Required = false, bool Nullable = false, Dictionary<string, Field>? Members = null);

/// <summary>The members a version 1 listing may have. Names are case-sensitive, and others are refused.</summary>
internal static partial class ListingShape
{
    private static Field Needed(Kind kind) => new(kind, Required: true);
    private static Field Optional(Kind kind) => new(kind, Nullable: true);
    private static Field Nested(Dictionary<string, Field> members) => new(Kind.Record, Nullable: true, Members: members);

    public static readonly Dictionary<string, Field> Listing = new(StringComparer.Ordinal)
    {
        ["Details"] = Nested(EventFields.Keys.ToDictionary(key => key, _ => new Field(Kind.Text))),
        ["Title"] = Needed(Kind.Text), ["Start"] = Needed(Kind.Time), ["End"] = Needed(Kind.Time), ["Venue"] = Needed(Kind.Text),
        ["Latitude"] = Needed(Kind.Number), ["Longitude"] = Needed(Kind.Number), ["Url"] = Needed(Kind.Text),
        ["Price"] = new(Kind.Decimal, Required: true, Nullable: true), ["MinAge"] = Needed(Kind.Whole), ["MaxAge"] = Needed(Kind.Whole),
        ["Interests"] = Needed(Kind.Words),
        ["VerifiedAt"] = Optional(Kind.Time), ["Sources"] = new(Kind.Whole), ["UnknownEnd"] = new(Kind.Flag),
        ["ImagePath"] = Optional(Kind.Text), ["Category"] = Optional(Kind.Text), ["Audience"] = Optional(Kind.Text),
        ["ChildRequired"] = new(Kind.Flag), ["Provider"] = Optional(Kind.Text),
        ["FirstSeen"] = Optional(Kind.Time), ["BirthToMonths"] = Optional(Kind.Whole),
        ["ProgrammeWindow"] = Nested(new() { ["Start"] = Needed(Kind.Time), ["End"] = Needed(Kind.Time) }),
        ["PublisherUpdatedAt"] = Optional(Kind.Time), ["PublisherVenue"] = Optional(Kind.Text),
        ["VenueCalendarUrl"] = Optional(Kind.Link), ["OrganizerUrl"] = Optional(Kind.Text),
        ["Corroboration"] = Nested(new() { ["Page"] = Needed(Kind.Text), ["PublisherTitle"] = Needed(Kind.Text) }),
        ["StartConflict"] = Nested(new() { ["Page"] = Needed(Kind.Link), ["OtherStart"] = Needed(Kind.Time) }),
        ["HoursUncertain"] = new(Kind.Flag), ["RegisterBy"] = Optional(Kind.Time),
        ["TicketQuote"] = Nested(new() { ["Minimum"] = Needed(Kind.Decimal), ["Maximum"] = Optional(Kind.Decimal), ["Extras"] = Optional(Kind.Text) }),
        ["DonationRequested"] = new(Kind.Flag),
        ["Facility"] = Nested(new()
        {
            ["Page"] = Needed(Kind.Link), ["ConfirmedIndoor"] = Needed(Kind.Flag), ["Status"] = Needed(Kind.Notice),
            ["CheckedAt"] = Optional(Kind.Time)
        }),
        ["Supervision"] = Nested(new()
        {
            ["Evidence"] = Needed(Kind.Link),
            ["Bands"] = new(Kind.Records, Required: true, Members: new() { ["ThroughAge"] = Needed(Kind.Whole), ["ChildrenPerCaregiver"] = Needed(Kind.Whole) })
        }),
        ["DetailCheckedAt"] = Optional(Kind.Time), ["AudienceUntil"] = Optional(Kind.Time)
    };

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(:\d{2}(\.\d{1,7})?)?(Z|[+-]\d{2}:\d{2})$", RegexOptions.CultureInvariant)]
    private static partial Regex WithOffset();

    public static bool Time(JsonElement value, out DateTimeOffset time)
    {
        time = default;
        return value.ValueKind == JsonValueKind.String && value.GetString() is { } text && WithOffset().IsMatch(text) &&
            DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
    }

    /// <summary>Reports every member that is unknown, repeated, missing or of the wrong kind.</summary>
    public static bool Check(JsonElement value, Dictionary<string, Field> members, string path, Action<string, string> report)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            report(path, "type");
            return false;
        }
        var passed = true;
        void Fail(string at, string code)
        {
            passed = false;
            report(at, code);
        }
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var ordinal = 0;
        foreach (var property in value.EnumerateObject())
        {
            ordinal++;
            // An unknown name came from the file, so only its position is reported.
            if (!members.TryGetValue(property.Name, out var field)) Fail(path, $"unknown_member #{ordinal}");
            else if (!seen.Add(property.Name)) Fail(path, "duplicate_property");
            else Member(property.Value, field, $"{path}.{property.Name}", Fail);
        }
        foreach (var (name, field) in members)
            if (field.Required && !seen.Contains(name)) Fail($"{path}.{name}", "missing");
        return passed;
    }

    private static void Member(JsonElement value, Field field, string path, Action<string, string> fail)
    {
        if (value.ValueKind == JsonValueKind.Null)
        {
            if (!field.Nullable) fail(path, "type");
            return;
        }
        var fits = field.Kind switch
        {
            Kind.Text => value.ValueKind == JsonValueKind.String,
            Kind.Number => value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number) && double.IsFinite(number),
            Kind.Decimal => value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out _),
            Kind.Whole => value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out _),
            Kind.Flag => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
            Kind.Words => value.ValueKind == JsonValueKind.Array && value.EnumerateArray().All(x => x.ValueKind == JsonValueKind.String),
            Kind.Notice => value.ValueKind == JsonValueKind.String && value.GetString() is { } notice && Enum.GetNames<Domain.Notice>().Contains(notice),
            Kind.Records => value.ValueKind == JsonValueKind.Array,
            _ => true
        };
        switch (field.Kind)
        {
            case Kind.Link:
                if (value.ValueKind != JsonValueKind.String || !Facts.PublicLink(value.GetString())) fail(path, "link");
                return;
            case Kind.Time:
                if (!Time(value, out _)) fail(path, "offset");
                return;
            case Kind.Record:
                Check(value, field.Members!, path, fail);
                return;
        }
        if (!fits) fail(path, "type");
        else if (field.Kind == Kind.Records)
        {
            var index = 0;
            foreach (var item in value.EnumerateArray()) Check(item, field.Members!, $"{path}[{index++}]", fail);
        }
    }
}
