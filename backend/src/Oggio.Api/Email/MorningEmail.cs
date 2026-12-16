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
        var html = "<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\">" +
            "<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">" +
            "<meta name=\"color-scheme\" content=\"light dark\"><style>" +
            "body{margin:0;padding:16px;background:#ffffff;color:#1c1b2e;font-family:Arial,sans-serif;font-size:16px;line-height:1.5}" +
            "main{max-width:600px;margin:0 auto}h1{font-size:24px}h2{font-size:20px}a{color:#00287a}" +
            ".button{display:inline-block;min-height:44px;line-height:44px;padding:0 20px;border-radius:22px;background:#00287a;color:#ffffff;text-decoration:none}" +
            ".foot{font-size:16px;color:#4a4860}" +
            "@media (prefers-color-scheme:dark){body{background:#14131f;color:#f4f3fb}a{color:#b9c6ff}" +
            ".button{background:#b9c6ff;color:#14131f}.foot{color:#c4c2d6}}" +
            $"</style></head><body><div style=\"display:none\">{E(preheader)}</div><main>{body}</main></body></html>";
        return new(to, OneLine($"Today: {picks[0].Title}"), OneLine(preheader), html, text.ToString(),
            new Dictionary<string, string>
            {
                ["List-Unsubscribe"] = $"<{unsubscribe}>",
                ["List-Unsubscribe-Post"] = "List-Unsubscribe=One-Click",
            });
    }

    private static string E(string value) => HtmlEncoder.Default.Encode(value);
    // A listing's title must never add a header.
    private static string OneLine(string value) => value.ReplaceLineEndings(" ");
}
