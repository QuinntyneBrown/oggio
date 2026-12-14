using System.Globalization;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public static class LineupOptions
{
    public static LineupProfile? Parse(string[] options, Catalog catalog)
    {
        if (options.Length == 0) return null;
        var preset = catalog.Lineup ?? throw new ArgumentException("Missing lineup preset.");
        var values = new Dictionary<string, string>();
        for (int i = 0; i < options.Length; i += 2)
        {
            var key = options[i];
            if (key is not ("--ages" or "--travel" or "--days" or "--interests" or "--prefer" or "--mode") ||
                i + 1 == options.Length || options[i + 1].StartsWith("--", StringComparison.Ordinal) ||
                !values.TryAdd(key, options[i + 1]))
                throw new ArgumentException("Provide one value per lineup option. See --help.");
        }

        static int Number(string value, int min, int max, string label) =>
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n >= min && n <= max
                ? n : throw new ArgumentException($"{label} must be a whole number from {min} to {max}.");
        static string[] Split(string value) => value.Split(',', StringSplitOptions.TrimEntries);
        static string[] Choices(string value, string[] allowed) => Split(value)
            .Select(v => allowed.FirstOrDefault(a => a.Equals(v, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException("Choose from " + string.Join(", ", allowed) + "."))
            .Distinct().ToArray();

        var walk = values.GetValueOrDefault("--mode", "drive") switch
        {
            "walk" => true, "drive" => false,
            _ => throw new ArgumentException("Use --mode walk or drive.")
        };
        var ages = values.TryGetValue("--ages", out var members)
            ? Split(members).Select(v => Number(v, 0, 120, "Age")).Distinct().ToArray() : preset.Ages;
        var interests = values.TryGetValue("--interests", out var interestsText) && !interestsText.Equals("all", StringComparison.OrdinalIgnoreCase)
            ? Choices(interestsText, [.. catalog.Interests, "Live sports"]) : [];
        return new(
            values.TryGetValue("--days", out var days) ? Number(days, 1, 30, "Days") : preset.Days,
            values.TryGetValue("--travel", out var travel) ? Number(travel, 1, 240, "Travel minutes") : walk ? 20 : preset.Minutes,
            ages, interests,
            values.TryGetValue("--prefer", out var preferred) ? Choices(preferred, Enum.GetNames<DayOfWeek>()) : [],
            walk);
    }
}
