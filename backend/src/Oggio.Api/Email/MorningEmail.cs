using System.Text;
using System.Text.Encodings.Web;
using Oggio.Domain;

namespace Oggio.Api.Email;

/// <summary>L2-189: today's picks as Today words them, in HTML and plain text with the same content.</summary>
internal static class MorningEmail
{
    private const string Reason = "You get this because you turned on Oggio’s morning email.";
    private const string Closing = "Plans can change. Open Oggio for the latest.";

    public static Mail Build(string to, string firstName, Pick[] picks, string site, string unsubscribe)
    {
        var heading = $"{(picks.Length == 1 ? "One good thing" : "Two good things")} today, {firstName}.";
        var preheader = $"{picks[0].When} · {picks[0].Venue}";
        var open = site + "/today";
        var text = new StringBuilder(heading).Append("\n\n");
        var body = new StringBuilder($"<h1>{E(heading)}</h1>");
        foreach (var pick in picks)
        {
            // L2-189: anything short of Verified carries the word Today shows for it.
            var title = pick.Confidence == "Verified" ? pick.Title : $"{pick.Title} ({pick.Confidence})";
            var facts = $"{pick.When} · {pick.Travel} · {pick.Price}";
            text.Append($"{title}\n{facts}\n{pick.Venue}\n{pick.Reason}\nSee the details: {pick.Url}\n\n");
            body.Append($"<h2>{E(title)}</h2><p>{E(facts)}<br>{E(pick.Venue)}</p><p>{E(pick.Reason)}</p>")
                .Append($"<p><a class=\"button\" href=\"{E(pick.Url)}\">See the details</a></p>");
        }
        text.Append($"{Closing}\nOpen Oggio: {open}\n\n{Reason}\nUnsubscribe: {unsubscribe}\n");
        body.Append($"<p>{E(Closing)}</p><p><a class=\"button\" href=\"{E(open)}\">Open Oggio</a></p>")
            .Append($"<p class=\"foot\">{E(Reason)} <a href=\"{E(unsubscribe)}\">Unsubscribe</a></p>");
        return Frame.Mail(to, $"Today: {picks[0].Title}", preheader, body.ToString(), text.ToString(), unsubscribe);
    }

    private static string E(string value) => HtmlEncoder.Default.Encode(value);
}
