using System.Globalization;
namespace Oggio.Domain;

public record Commitment(Guid Id, string Name, string Day, string Start, string End, string Who = "Everyone", string Where = "")
{
    public bool IsValid() => Name.Length is > 0 and <= 60 && Where.Length <= 80 && Enum.GetNames<DayOfWeek>().Contains(Day)
       && TimeOnly.TryParseExact(Start, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var begin)
       && TimeOnly.TryParseExact(End, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var finish)
       && finish > begin;

    internal IEnumerable<(DateTimeOffset Start, DateTimeOffset End)> WindowsOn(DateTime date, TimeZoneInfo zone)
    {
        if (Day != date.DayOfWeek.ToString()) yield break;
        var begin = Occurrences(date + TimeSpan.Parse(Start, CultureInfo.InvariantCulture), zone);
        var end = Occurrences(date + TimeSpan.Parse(End, CultureInfo.InvariantCulture), zone);
        if (begin.First == end.First) yield break;
        yield return (begin.First, end.First);
        if (begin.Last != begin.First || end.Last != end.First) yield return (begin.Last, end.Last);
    }

    private static (DateTimeOffset First, DateTimeOffset Last) Occurrences(DateTime local, TimeZoneInfo zone)
    {
        // Clip a skipped hour to the next real minute. Check both occurrences of a repeated hour.
        while (zone.IsInvalidTime(local)) local = local.AddMinutes(1);
        if (zone.IsAmbiguousTime(local))
        {
            var offsets = zone.GetAmbiguousTimeOffsets(local);
            return (new(local, offsets.Max()), new(local, offsets.Min()));
        }
        var instant = new DateTimeOffset(local, zone.GetUtcOffset(local));
        return (instant, instant);
    }
}
