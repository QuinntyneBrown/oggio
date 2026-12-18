using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public record LocalDates(DateOnly From, DateOnly Through)
{
    public bool Contains(DateOnly day) => day >= From && day <= Through;
    public bool Valid() => From <= Through;
}

// Times are wall-clock limits on the local day of the event. A rule
// applies to the party if any of its children is in the age band.
public record TravelRule(TimeOnly? ReadyAt = null, TimeOnly? HomeBy = null,
    DayOfWeek[]? Days = null, int MinAge = 0, int MaxAge = 17,
    string[]? Families = null, LocalDates[]? Except = null)
{
    internal bool Applies(FamilyQuery family) =>
        (Families == null || Families.Contains(family.Id, StringComparer.OrdinalIgnoreCase)) &&
        family.Ages.Any(age => age >= MinAge && age <= MaxAge);

    internal bool Allows(DateOnly day, FamilyTrip trip)
    {
        if (Days != null && !Days.Contains(day.DayOfWeek) || Except?.Any(x => x.Contains(day)) == true)
            return true;
        if (ReadyAt is { } start && (DateOnly.FromDateTime(trip.LeaveBy.Date) != day ||
            trip.LeaveBy.TimeOfDay < start.ToTimeSpan())) return false;
        return HomeBy is not { } end || trip.HomeAt is { } back &&
            DateOnly.FromDateTime(back.Date) == day && back.TimeOfDay <= end.ToTimeSpan();
    }

    internal bool Valid(ISet<string> known) =>
        (ReadyAt != null || HomeBy != null) && !(ReadyAt > HomeBy) &&
        MinAge is >= 0 and <= 17 && MaxAge >= MinAge && MaxAge <= 17 &&
        (Days == null || Days.Length > 0 && Days.All(Enum.IsDefined) && Days.Distinct().Count() == Days.Length) &&
        (Families == null || Families.Length > 0 && Families.All(known.Contains) &&
            Families.Distinct(StringComparer.OrdinalIgnoreCase).Count() == Families.Length) &&
        (Except == null || Except.Length <= 512 && Except.All(period => period?.Valid() == true));
}

public record FamilyTrip(int TravelMinutes, DateTimeOffset LeaveBy, DateTimeOffset? HomeAt);

public record FamilyAvailability(TravelRule[] Rules, int ArriveEarlyMinutes = 0,
    int TravelBufferPercent = 0, LocalDates? Coverage = null, string? Attribution = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool RequireScheduleCheck { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int MinimumNoticeMinutes { get; init; }

    private static readonly JsonSerializerOptions Settings = new(JsonSerializerDefaults.Web)
    {
        AllowDuplicateProperties = false, RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        NumberHandling = JsonNumberHandling.Strict, PropertyNameCaseInsensitive = false,
        Converters = { new LocalClock(), new Weekday() },
        WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private sealed class LocalClock : JsonConverter<TimeOnly>
    {
        public override TimeOnly Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.String && TimeOnly.TryParseExact(reader.GetString(), "HH:mm",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ? time : throw new JsonException();

        public override void Write(Utf8JsonWriter writer, TimeOnly value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString("HH:mm", CultureInfo.InvariantCulture));
    }

    private sealed class Weekday : JsonConverter<DayOfWeek>
    {
        public override DayOfWeek Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.String && reader.GetString() is { } name &&
                Enum.TryParse<DayOfWeek>(name, true, out var day) && name.Equals(day.ToString(), StringComparison.OrdinalIgnoreCase)
                && Enum.IsDefined(day) ? day : throw new JsonException();

        public override void Write(Utf8JsonWriter writer, DayOfWeek value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString());
    }

    public string Json() => JsonSerializer.Serialize(this, Settings);

    public static FamilyAvailability Read(Stream json, FamilyQuery[] families)
    {
        var known = families.Select(f => f.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        try
        {
            var file = JsonSerializer.Deserialize<FamilyAvailability>(json, Settings);
            if (file is { TravelBufferPercent: >= 0 and <= 100, ArriveEarlyMinutes: >= 0 and <= 240,
                MinimumNoticeMinutes: >= 0 and <= 43_200,
                Rules.Length: <= 128 } && (file.RequireScheduleCheck || file.Rules.Length > 0 ||
                file.TravelBufferPercent + file.ArriveEarlyMinutes + file.MinimumNoticeMinutes > 0)
                && file.Coverage?.Valid() != false && file.Rules.All(rule => rule?.Valid(known) == true)) return file;
        }
        catch (JsonException) { }
        throw new ArgumentException("Invalid availability file. Check times, date ranges, household IDs and schedule settings.");
    }

    internal Func<RankedOuting, FamilyTrip?> Planner(FamilyQuery query, TimeZoneInfo zone,
        DateOnly first, DateOnly last, DateTimeOffset now)
    {
        if (Coverage != null && (!Coverage.Contains(first) || !Coverage.Contains(last)))
            throw new ArgumentException("The availability file does not cover the entire search window.");
        var relevant = Rules.Where(rule => rule.Applies(query)).ToArray();
        // Measure elapsed time once, including across a change in local
        // clocks. The family must still be able to register at this point.
        var ready = now.AddMinutes(MinimumNoticeMinutes);
        return match =>
        {
            var minutes = (int)Math.Ceiling(match.Minutes * (100 + TravelBufferPercent) / 100m);
            var item = match.Event;
            // A repeated date and time cannot establish that seats remain.
            // A current download alone also cannot clear a publisher warning.
            // The check must exist. How long ago it was made decides nothing (L2-390).
            if (RequireScheduleCheck && (item.VerifiedAt is not { } at || at > now ||
                item.NeedsAvailabilityCheck(now) || item.StartConflict != null ||
                item.Facility?.Status is Notice.Alert or Notice.ClosureReported or Notice.SiteNotice)) return null;
            var leave = item.Start.AddMinutes(-minutes - ArriveEarlyMinutes);
            if (minutes > query.Minutes || leave < ready || item.RegistrationClosed(ready)) return null;
            var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(item.Start, zone).Date);
            var trip = new FamilyTrip(minutes, TimeZoneInfo.ConvertTime(leave, zone),
                item.UnknownEnd ? null : TimeZoneInfo.ConvertTime(item.End.AddMinutes(minutes), zone));
            return relevant.All(rule => rule.Allows(day, trip)) ? trip : null;
        };
    }
}
