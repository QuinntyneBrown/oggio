using System.Globalization;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public enum AdmissionPreference { Any, PreferFree, Free }

public record FamilyQuery(string Id, Place Origin, int Adults, int[] Ages, bool Walk, int Minutes,
    DayOfWeek[] Days, TimeOnly Earliest, TimeOnly Latest, AdmissionPreference Admission, string[] Interests)
{
    // Names and narrative goals are for the human reader. Neither is needed to
    // run a search and neither should appear in the machine-readable results.
    private const string Header = "id\thome\tfamily\tadults\tages\tmode\tminutes\tdays\tearliest\tlatest\tadmission\tinterests\tgoal";

    public bool LocalOrigin { get; init; }

    public static FamilyQuery[] Read(IEnumerable<string> lines, Catalog catalog, Stream? origins = null)
    {
        var areas = origins == null ? null : FamilyOrigins.Read(origins, catalog);
        var used = new HashSet<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var interests = SearchTopics.Choices(catalog);
        var days = Enum.GetValues<DayOfWeek>();
        var rows = new List<FamilyQuery>();
        var line = 0;
        foreach (var text in lines)
        {
            line++;
            ArgumentException Invalid(string field) => new($"Invalid {field} on line {line} of the family file.");
            if (line == 1)
            {
                if (text != Header) throw Invalid("header");
                continue;
            }

            var fields = text.Split('\t', StringSplitOptions.TrimEntries);
            if (fields.Length != 13) throw Invalid("column count");
            var id = fields[0];
            if (id.Length is < 1 or > 64 || !char.IsAsciiLetterOrDigit(id[0]) ||
                id.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_' or '.')) || !seen.Add(id))
                throw Invalid("or duplicate ID");

            static string[] Split(string value) => value.Split(',', StringSplitOptions.TrimEntries);
            int Number(string value, int min, int max, string field) =>
                int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n >= min && n <= max
                    ? n : throw Invalid(field);
            TimeOnly Time(string value) =>
                TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
                    ? t : throw Invalid("local time");
            DayOfWeek Day(string value)
            {
                foreach (var day in days)
                    if (day.ToString()[..3].Equals(value, StringComparison.OrdinalIgnoreCase)) return day;
                throw Invalid("weekday");
            }

            var start = Time(fields[8]);
            var end = Time(fields[9]);
            if (start > end) throw Invalid("start window");
            var home = FamilyOrigins.Key(fields[1]);
            var point = areas?.GetValueOrDefault(home);
            if (point != null) used.Add(home);
            rows.Add(new(id, point ?? Place.Find(fields[1], catalog) ?? throw Invalid("home area"),
                Number(fields[3], 1, int.MaxValue, "adult count"),
                Split(fields[4]).Select(age => Number(age, 0, 17, "child age")).ToArray(),
                fields[5] switch { "walk" => true, "drive" => false, _ => throw Invalid("travel mode") },
                Number(fields[6], 1, 240, "travel limit"),
                fields[7] == "*" ? days : Split(fields[7]).Select(Day).Distinct().ToArray(),
                start, end, fields[10] switch
                {
                    "free" => AdmissionPreference.Free, "prefer-free" => AdmissionPreference.PreferFree,
                    "any" => AdmissionPreference.Any, _ => throw Invalid("admission preference")
                },
                Split(fields[11]).Select(v => interests.FirstOrDefault(i =>
                    i.Equals(v, StringComparison.OrdinalIgnoreCase)) ?? throw Invalid("interest")).Distinct().ToArray())
                { LocalOrigin = point != null });
        }
        if (areas != null && used.Count != areas.Count)
            throw new ArgumentException("Every area in the origins file must match a home in the family file.");
        return rows.Count > 0 ? rows.ToArray() : throw new ArgumentException("No families in the family file.");
    }
}
