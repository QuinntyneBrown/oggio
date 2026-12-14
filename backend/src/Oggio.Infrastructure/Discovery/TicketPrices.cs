using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// Only read a designated admission field on a reviewed local programme.
// Never turn a concession price, starting price or donation into "free".
internal static partial class TicketPrices
{
    [GeneratedRegex(@"\A\$(?<low>[1-9]\d{0,4}(?:\.\d{2})?|0\.\d{2})" +
        @"(?:\s*(?:-|–|to)\s*\$(?<high>[1-9]\d{0,4}(?:\.\d{2})?|0\.\d{2}))?" +
        @"(?:\s*\+\s*(?<extra>HST|GST|tax|fees)(?<service> \(plus (?:[a-zA-Z]{2,24} )?fees\))?)?\z",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Quote();

    public static TicketQuote? Read(string value, bool starting = false)
    {
        if (value.Length > 100 || Quote().Match(value) is not { Success: true } match) return null;
        static bool Amount(string text, out decimal n) => decimal.TryParse(text,
            NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out n) && n > 0;
        if (!Amount(match.Groups["low"].Value, out var low)) return null;
        decimal? high = starting ? null : low;
        if (match.Groups["high"] is { Success: true } second)
        {
            if (starting || !Amount(second.Value, out var n) || n < low) return null;
            high = n;
        }
        var extra = match.Groups["extra"].Value.ToUpperInvariant() switch
        {
            "HST" => "HST", "GST" => "GST", "TAX" => "tax", "FEES" => "fees", _ => null
        };
        if (match.Groups["service"].Success)
        {
            if (extra is null or "fees") return null;
            extra += " and fees";
        }
        return new(low, high, extra);
    }

    public static (bool Free, bool Donation, TicketQuote? Quote) Visible(IDocument page)
    {
        var badges = page.QuerySelectorAll(".price-free");
        var prices = page.QuerySelectorAll(".price");
        if (badges.Length != 0)
            return (badges is [var badge] && Attendance.WordsIn(badge) == "Free" && prices.Length == 0, false, null);
        if (prices is not [var price] || price.QuerySelectorAll(".label") is not [var title] ||
            price.QuerySelectorAll(".value") is not [var amount]) return default;
        var fields = price.QuerySelectorAll(".price-comment");
        if (fields.Length > 1) return default;
        var label = Attendance.WordsIn(title);
        var value = Attendance.WordsIn(amount);
        var suffix = fields is [var info] ? " " + Attendance.WordsIn(info) : "";
        var text = Attendance.WordsIn(price);
        if (text != label + " : " + value + suffix && text != label + " " + value + suffix) return default;
        return label switch
        {
            "Tickets start at" => (false, false, Read(value + suffix, starting: true)),
            "Admission by donation" when value is "$0.00" or "$0" && suffix == "" => (false, true, null),
            _ => default
        };
    }
}
