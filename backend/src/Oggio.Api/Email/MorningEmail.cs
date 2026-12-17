using System.Globalization;
using System.Text;
using Oggio.Domain;
using static Oggio.Api.Email.Frame;

namespace Oggio.Api.Email;

/// <summary>L2-189: today's picks as Today words them, in HTML and plain text with the same content.</summary>
public static class MorningEmail
{
    private const string Reason = "You get this because you turned on Oggio’s morning email.";
    private const string Closing = "Plans can change. Open Oggio for the latest.";

    public static Mail Build(string to, string firstName, DateOnly date, Pick[] picks, string site, string unsubscribe)
    {
        var day = date.ToString("dddd d MMMM", CultureInfo.InvariantCulture);
        var heading = $"{(picks.Length == 1 ? "One good thing" : "Two good things")} today, {firstName}.";
        var open = site + "/today";
        var text = new StringBuilder($"{day}\n{heading}\n\n");
        var rows = new StringBuilder(Row("0", Soft(E(day)) + Title(heading, above: 4)));
        foreach (var (at, pick) in picks.Index())
        {
            // L2-189: anything short of Verified carries the word Today shows for it.
            var label = pick.Confidence == "Verified" ? null : pick.Confidence;
            var facts = $"{pick.When} · {pick.Travel} · {pick.Price}";
            text.Append($"{pick.Title}{(label == null ? "" : $" ({label})")}\n{facts}\n{pick.Venue}\n{pick.Reason}\nSee the details: {pick.Url}\n\n");
            rows.Append(Row(at == 0 ? "32px 0 0" : "24px 0 0", Event(pick.Title, label) + Soft($"{E(facts)}<br>{E(pick.Venue)}", above: 4), line: at > 0))
                .Append(Row("16px 0 0", Note(Ink(E(pick.Reason)))))
                .Append(Row("16px 0 24px", Button("See the details", pick.Url, main: false, about: pick.Title)));
        }
        text.Append($"{Closing}\nOpen Oggio: {open}\n\n{Reason}\nUnsubscribe: {unsubscribe}\nChange in My Account: {site}/account\n");
        rows.Append(Row("24px 0 0", Soft(E(Closing)), line: true)).Append(Row("16px 0 0", Button("Open Oggio", open)));
        var foot = Small(E(Reason)) + Small($"{Link("Unsubscribe", unsubscribe)} · {Link("Change in My Account", site + "/account")}", above: 4);
        return Frame.Build(to, $"Today: {picks[0].Title}", $"{picks[0].When} · {picks[0].Venue}", site, rows.ToString(), foot, text.ToString())
            .WithStop(unsubscribe);
    }
}
