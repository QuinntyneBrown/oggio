using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Oggio.Api.Email;

namespace Oggio.Api.Share;

/// <summary>
/// L2-289: one event from one family to one person, in HTML and plain text with the same content. It keeps the
/// light design in every mail app, because the person reading it may never have seen Oggio.
/// </summary>
internal static class ShareEmail
{
    private const string About = "Oggio picks one good thing to do each day, chosen for your family and your plans.";
    // The values of the design system's light theme. A mail app can't read its tokens.
    private const string Style =
        "body{margin:0;padding:16px;background:#f8f6ff;color:#002b80;font-family:Arial,sans-serif;font-size:16px;line-height:1.5}" +
        "main{max-width:600px;margin:0 auto;padding:24px 20px;box-sizing:border-box;background:#ffffff;border:1px solid #e1dbef;border-radius:16px;overflow-wrap:anywhere}" +
        "a{color:#002b80}h1{margin:0 0 16px;font-size:24px;line-height:1.25}h2{margin:16px 0 8px;font-size:20px;line-height:1.3}p{margin:0 0 12px}" +
        ".mark{display:inline-block;margin-bottom:16px;font-size:28px;font-weight:bold;line-height:1;text-decoration:none}.mark span{color:#7e2ee9}" +
        ".note{margin:0 0 16px;padding:12px 16px;border-radius:16px;background:#efe9fb}.note span{display:block;color:#4a5478;font-size:14px}" +
        "img{display:block;width:100%;max-width:100%;height:auto;border:0;border-radius:16px}" +
        "table{width:100%;margin:0 0 16px;border-collapse:collapse}th,td{padding:8px 0;border-top:1px solid #e1dbef;text-align:left;vertical-align:top}" +
        "th{width:72px;color:#4a5478;font-weight:normal}td{font-weight:bold}" +
        ".button{display:block;min-height:48px;line-height:48px;border-radius:24px;background:#7e2ee9;color:#ffffff;font-weight:bold;text-align:center;text-decoration:none}" +
        ".small{color:#4a5478;font-size:14px}.center{margin-top:8px;text-align:center}.close{margin-top:16px;padding-top:12px;border-top:1px solid #e1dbef}" +
        ".foot{max-width:600px;margin:0 auto;padding:16px 20px;box-sizing:border-box;overflow-wrap:anywhere}";

    // Letters of every language stay readable in the source. Anything that could be markup is still escaped.
    private static readonly HtmlEncoder Html = HtmlEncoder.Create(UnicodeRanges.All);

    /// <param name="sender">The first name, already fit for strangers to read.</param>
    /// <param name="one">The link that stops this sender.</param>
    /// <param name="all">The link that stops every sender.</param>
    public static Mail Build(string to, string name, string sender, string? note, SharedEvent item, string site, string one, string all,
        string postal)
    {
        // A household can hold a name that a stranger's email should not. Greet without it.
        var hello = ShareText.NameProblem(name) == null ? $"Hi {name}," : "Hi,";
        var heading = $"{sender} thought you’d like this";
        var why = $"You got this because {sender} added {to} to share events with.";
        (string Label, string Value)[] facts = [("When", item.When), ("Where", item.Where), (item.FactLabel, item.Fact)];

        var text = new StringBuilder($"{hello}\n\n{heading}\n\n");
        var body = new StringBuilder($"<main><a class=\"mark\" href=\"{E(site)}\">oggi<span>o</span></a><p>{E(hello)}</p><h1>{E(heading)}</h1>");
        if (note != null)
        {
            text.Append($"“{note}”\n— {sender}\n\n");
            body.Append($"<blockquote class=\"note\">“{E(note).Replace("&#xA;", "<br>")}”<span>— {E(sender)}</span></blockquote>");
        }
        if (item.Image != null) body.Append($"<img src=\"{E(site + item.Image)}\" alt=\"\" width=\"560\">");
        text.Append($"{item.Title}\n").AppendJoin("", facts.Select(x => $"{x.Label}: {x.Value}\n")).Append('\n');
        body.Append($"<h2>{E(item.Title)}</h2><table>")
            .AppendJoin("", facts.Select(x => $"<tr><th scope=\"row\">{E(x.Label)}</th><td>{E(x.Value)}</td></tr>")).Append("</table>");
        if (item.Link != null)
        {
            text.Append($"See the event: {item.Link}\n\n");
            body.Append($"<a class=\"button\" href=\"{E(item.Link)}\">See the event</a><p class=\"small center\">{E(item.Link)}</p>");
        }
        text.Append($"{About}\nFind yours at oggio.ca: {site}\n\n{why}\nStop emails from {sender}: {one}\nStop all Oggio emails: {all}\nOggio · {postal}\n");
        body.Append($"<div class=\"close\"><p>{E(About)}</p><p><a href=\"{E(site)}\">Find yours at oggio.ca</a></p></div></main>")
            .Append($"<p class=\"foot small\">{E(why)}<br><a href=\"{E(one)}\">Stop emails from {E(sender)}</a> · ")
            .Append($"<a href=\"{E(all)}\">Stop all Oggio emails</a><br>Oggio · {E(postal)}</p>");

        var preheader = OneLine($"{item.When} · {item.Where}");
        var html = "<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\">" +
            "<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><meta name=\"color-scheme\" content=\"light only\">" +
            $"<title>{E(heading)}</title><style>{Style}</style></head><body><div style=\"display:none\">{E(preheader)}</div>{body}</body></html>";
        return new(to, OneLine($"{sender} shared: {item.Title}"), preheader, html, text.ToString(), new Dictionary<string, string>
        {
            ["List-Unsubscribe"] = $"<{one}>", ["List-Unsubscribe-Post"] = "List-Unsubscribe=One-Click",
        })
        { From = "hello@oggio.ca", FromName = $"{sender} via Oggio" };
    }

    private static string E(string value) => Html.Encode(value);

    // A listing's title must never add a header.
    private static string OneLine(string value) => value.ReplaceLineEndings(" ");
}
