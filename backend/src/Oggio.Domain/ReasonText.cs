using System.Globalization;

namespace Oggio.Domain;

public static class ReasonText
{
    private static string Plain(string text) => text.Replace("<", "").Replace(">", "").ReplaceLineEndings(" ");

    public static string PlanLabel(Commitment plan) => Plain(plan.Who == "Everyone"
        ? plan.Name
        : $"{plan.Who}’s {plan.Name}");

    public static string For(string reason, DateTime start, Commitment[] plans)
    {
        var recent = plans.Where(plan => plan.Day == start.DayOfWeek.ToString())
            .Where(plan => (start.TimeOfDay - TimeSpan.Parse(plan.End, CultureInfo.InvariantCulture)).TotalMinutes is >= 0 and <= 120)
            .MaxBy(plan => plan.End, StringComparer.Ordinal);
        var text = Plain(reason);
        if (recent != null) text += $" It starts after {PlanLabel(recent)}.";
        if (text.Length <= 135) return text;

        // Keep the ellipsis inside the budget without breaking a composed character.
        var boundary = StringInfo.ParseCombiningCharacters(text).Last(index => index < 135);
        return text[..boundary].TrimEnd() + "…";
    }
}
