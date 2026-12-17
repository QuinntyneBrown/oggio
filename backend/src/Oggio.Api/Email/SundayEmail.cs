using System.Globalization;
using Oggio.Domain;
using static Oggio.Api.Email.Frame;

namespace Oggio.Api.Email;

/// <summary>L2-190: seven days as Ahead lists them. No reasons, names or times of day.</summary>
public static class SundayEmail
{
    private const string Heading = "Your week ahead.", Home = "A day at home";
    private const string Lead = "The best bet for each day, Monday to Sunday. Picks firm up as the day gets closer.";
    private const string Reason = "You get this because you turned on Oggio’s Sunday look-ahead.";

    public static Mail Build(string to, OutingDay[] week, string site, string unsubscribe)
    {
        var good = week.Count(day => day.Picks.Length > 0);
        var see = site + "/ahead";
        var days = week.Select(day => (Day: Date(day, "dddd"), Date: Date(day, "d MMMM"), Best: day.Picks.FirstOrDefault(), day.Confidence)).ToArray();
        var text = $"{Heading}\n{Lead}\n\n" +
            string.Concat(days.Select(x => $"{x.Day} {x.Date}: {(x.Best == null ? Home : $"{x.Best.Title}, {x.Best.Venue} ({x.Confidence})")}\n")) +
            $"\nSee the week: {see}\n\n{Reason}\nUnsubscribe: {unsubscribe}\nChange in My Account: {site}/account\n";
        var table = days.Select(x => ($"{x.Day}{Aside("div", x.Date, 14)}",
            x.Best == null ? Aside("span", Home) : $"{E(x.Best.Title)}<br>{Aside("span", x.Best.Venue)} {Label(x.Confidence)}"));
        var rows = Row("0", Title(Heading) + Soft(E(Lead), above: 12)) + Row("20px 0 0", Facts(table, width: 104, size: 16, room: 12, closed: true)) +
            Row("24px 0 0", Button("See the week", see));
        var foot = Small(E(Reason)) + Small($"{Link("Unsubscribe", unsubscribe)} · {Link("Change in My Account", site + "/account")}", above: 4);
        return Frame.Build(to, $"Your week ahead: {good} good {(good == 1 ? "day" : "days")}", "The best bet for each day", site, rows, foot, text)
            .WithStop(unsubscribe);
    }

    private static string Date(OutingDay day, string format) => day.Date.ToString(format, CultureInfo.InvariantCulture);
}
