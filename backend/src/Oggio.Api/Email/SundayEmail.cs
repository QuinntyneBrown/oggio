using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Oggio.Domain;

namespace Oggio.Api.Email;

/// <summary>L2-190: seven days as Ahead lists them. No reasons, names or times of day.</summary>
internal static class SundayEmail
{
    private const string Lead = "The best bet for each day, Monday to Sunday. Picks firm up as the day gets closer.";
    private const string Reason = "You get this because you turned on Oggio’s Sunday look-ahead.";

    public static Mail Build(string to, OutingDay[] week, string site, string unsubscribe)
    {
        var good = week.Count(day => day.Picks.Length > 0);
        var heading = "Your week ahead.";
        var see = site + "/ahead";
        var text = new StringBuilder($"{heading}\n{Lead}\n\n");
        var body = new StringBuilder($"<h1>{E(heading)}</h1><p>{E(Lead)}</p><ol>");
        foreach (var day in week)
        {
            var date = day.Date.ToString("dddd, MMM d", CultureInfo.InvariantCulture);
            var best = day.Picks.FirstOrDefault() is { } pick
                ? $"{pick.Title}, {pick.Venue} ({day.Confidence})" : "A day at home";
            text.Append($"{date}: {best}\n");
            body.Append($"<li><strong>{E(date)}</strong><br>{E(best)}</li>");
        }
        text.Append($"\nSee the week: {see}\n\n{Reason}\nUnsubscribe: {unsubscribe}\nChange in My Account: {site}/account\n");
        body.Append($"</ol><p><a class=\"button\" href=\"{E(see)}\">See the week</a></p>")
            .Append($"<p class=\"foot\">{E(Reason)} <a href=\"{E(unsubscribe)}\">Unsubscribe</a> · ")
            .Append($"<a href=\"{E(site)}/account\">Change in My Account</a></p>");
        return Frame.Mail(to, $"Your week ahead: {good} good {(good == 1 ? "day" : "days")}",
            "The best bet for each day", body.ToString(), text.ToString(), unsubscribe);
    }

    private static string E(string value) => HtmlEncoder.Default.Encode(value);
}
