using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class RegistrationCalendar
{
    // A displayed last day without a clock cannot establish a precise
    // deadline. Never use a registration clock as a performance time.
    private static bool Deadline(IElement body, string zone, DateTimeOffset start, out DateTimeOffset? deadline)
    {
        deadline = null;
        var labels = body.QuerySelectorAll(".RegistrationArea [id$=LabelRegisterButtonError]");
        if (labels.Length == 0) return true;
        const string hidden = "[hidden],[aria-hidden=true],template,del,s,strike";
        if (labels is not [var label] || label.Closest(hidden) != null || label.QuerySelector(hidden) != null)
            return false;
        var text = WordsIn(label);
        if (!text.StartsWith("Registration ends", StringComparison.OrdinalIgnoreCase))
            return !text.Contains("closed", StringComparison.OrdinalIgnoreCase) &&
                !text.Contains("registration has ended", StringComparison.OrdinalIgnoreCase);
        var match = Cutoff().Match(text);
        if (!match.Success || !DateTime.TryParseExact(match.Groups[1].Value, "M/d/yyyy h:mm tt", English,
                DateTimeStyles.None, out var local) || Facts.ParseDate(local.ToString("s", English), zone) is not { } at ||
            at > start) return false;
        var tz = TimeZoneInfo.FindSystemTimeZoneById(zone);
        var name = tz.IsDaylightSavingTime(at) ? tz.DaylightName : tz.StandardName;
        var initials = string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(part => part[0]));
        if (match.Groups[2].Value != initials) return false;
        deadline = at;
        return true;
    }

    private static TicketQuote? WorkshopFee(string description)
    {
        if (OnePerBooking().Matches(description) is not [var unit] || PublicFee().Matches(description) is not [var fee] ||
            !decimal.TryParse(fee.Groups[1].Value, NumberStyles.AllowDecimalPoint, English, out var price) || price <= 0)
            return null;
        return new(price, price, $"per {unit.Groups[1].Value.ToLowerInvariant()} plus {fee.Groups[2].Value} and admission");
    }

    [GeneratedRegex(@"(?:^|[.!?] |\bRegistration Information )Registration (?:is )?required(?:$|[.!](?:$| ))", Case)]
    private static partial Regex Required();
    [GeneratedRegex(@"\ARegistration ends (\d{1,2}/\d{1,2}/\d{4} \d{1,2}:\d{2} [AP]M) ([A-Z]{2,6})\z")]
    private static partial Regex Cutoff();
    [GeneratedRegex(@"\b(?:performances?|concert|showtimes?|reception|drop[- ]?in|sessions?|doors|self[- ]guided|" +
        @"minutes?|hours?)\b|\d:\d{2}|\d\s*[ap]\.?m\b", Case)]
    private static partial Regex OtherSchedule();
    [GeneratedRegex(@"\bOne (creation|project|kit|craft|item) per registration\b", Case)]
    private static partial Regex OnePerBooking();
    [GeneratedRegex(@"\bPublic: \$([0-9]{1,4}(?:\.[0-9]{2})?) *\+ *(HST|GST|tax) \(admission not included\)", Case)]
    private static partial Regex PublicFee();
}
