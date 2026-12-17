using System.Text.Encodings.Web;
using System.Text.Unicode;

namespace Oggio.Api.Email;

/// <summary>
/// The card every email is drawn on (L2-189 criteria 6, 7 and 10). Each element carries its own look, because many mail
/// apps leave out the style sheet. The sheet only adds wider margins and the dark colours. Tables hold the layout
/// together, because Outlook gives no other element room inside. The values are the design system's: the mocks in
/// docs/mocks/notifications draw the same card with its tokens, and the browser checks compare the two.
/// </summary>
internal static class Frame
{
    private const string InkColour = "#002b80", SoftColour = "#46557e", LineColour = "#e0daf3", Rule = ";border-top:1px solid " + LineColour;
    private const string Sans = "font-family:'DM Sans','Helvetica Neue',Helvetica,Arial,sans-serif;";
    private const string Brand = "font-family:'Fredoka',ui-rounded,'Helvetica Neue',Arial,sans-serif;font-weight:600;";
    private const string Table = "<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\"";

    private const string Wide = "<style>@media (min-width:576px){.around{padding:40px 24px !important}" +
        ".in{padding-left:40px !important;padding-right:40px !important}.title{font-size:30px !important}}</style>\n";

    private const string Dark = "<style>:root{color-scheme:light dark;supported-color-schemes:light dark}" +
        "@media (prefers-color-scheme:dark){.page,.label{background:#071a47 !important}.card{background:#0c2255 !important}" +
        ".note{background:#001033 !important}.ink{color:#f5f2ff !important}.soft{color:#b4bedd !important}" +
        ".line{border-color:#1d3570 !important}.quiet{border-color:#7f8cc0 !important}.main{background:#dcb7ff !important}" +
        ".on{color:#001033 !important}.day{display:none !important}.night{display:block !important;max-height:none !important}}</style>\n";

    // Apple Mail links dates and places by itself, in blue. A sheet of its own, because Gmail can drop one with such a rule.
    private const string Apple = "<style>a[x-apple-data-detectors]{color:inherit !important;font:inherit !important;" +
        "text-decoration:none !important}</style>\n";

    // Classic Outlook draws a missing first typeface as Times New Roman.
    private const string Outlook = "<!--[if mso]><style>body,table,td,th,div,p,h1,h2,a,span{font-family:Arial,sans-serif !important}</style><![endif]-->";

    // An inbox fills the rest of its line with the start of the body, so it finds only blanks there (L2-189 criterion 3).
    private static readonly string Blanks = string.Concat(Enumerable.Repeat("&#8199;&#65279;&#847; ", 80));

    // Letters of every language stay readable in the source. Anything that could be markup is still escaped.
    private static readonly HtmlEncoder Html = HtmlEncoder.Create(UnicodeRanges.All);

    /// <param name="rows">The card under the wordmark, made with <see cref="Row"/>.</param>
    /// <param name="foot">The small print under the card, made with <see cref="Small"/>.</param>
    /// <param name="dark">False keeps the light design on a dark device.</param>
    /// <param name="below">The room under the last row.</param>
    public static Mail Build(string to, string subject, string preheader, string site, string rows, string foot, string text,
        bool dark = true, int below = 32)
    {
        (subject, preheader) = (OneLine(subject), OneLine(preheader));
        var schemes = dark ? "light dark" : "light only";
        var html = $"""
            <!doctype html>
            <html lang="en"><head><meta charset="utf-8">
            <meta name="viewport" content="width=device-width,initial-scale=1">
            <meta name="color-scheme" content="{schemes}"><meta name="supported-color-schemes" content="{schemes}">
            <meta name="format-detection" content="telephone=no,date=no,address=no,email=no,url=no">
            <title>{E(subject)}</title>
            {Wide}{(dark ? Dark : "")}{Apple}{Outlook}
            </head>
            <body class="page" style="margin:0;padding:0;background:#efebfc">
            <div style="display:none;max-height:0;overflow:hidden">{E(preheader)}{Blanks}</div>
            <div role="article" aria-roledescription="email" aria-label="{E(subject)}" lang="en">
            {Table} class="page" bgcolor="#efebfc" style="background:#efebfc"><tr><td class="around" align="center" style="padding:24px 12px">
            <!--[if mso]><table role="presentation" width="600" align="center" cellpadding="0" cellspacing="0" border="0"><tr><td><![endif]-->
            {Table} class="card" bgcolor="#ffffff" style="max-width:600px;background:#ffffff;border-radius:16px">
            <tr><td class="in" align="left" style="padding:31px 24px {below}px;word-break:break-word">
            {Table}>
            {Row("0 0 23px", Wordmark(site, dark))}{rows}</table>
            </td></tr></table>
            {Table} class="foot" style="max-width:600px"><tr><td align="center" style="padding:20px 8px 0;word-break:break-word">
            {foot}</td></tr></table>
            <!--[if mso]></td></tr></table><![endif]-->
            </td></tr></table>
            </div>
            </body></html>
            """.ReplaceLineEndings("\n");
        return new(to, subject, preheader, html, text, new Dictionary<string, string>());
    }

    /// <summary>Adds the button a mail app shows for stopping these emails.</summary>
    public static Mail WithStop(this Mail mail, string unsubscribe) => mail with
    {
        Headers = new Dictionary<string, string>
        {
            ["List-Unsubscribe"] = $"<{unsubscribe}>",
            ["List-Unsubscribe-Post"] = "List-Unsubscribe=One-Click",
        },
    };

    public static string E(string value) => Html.Encode(value);

    /// <summary>One row of the card.</summary>
    /// <param name="space">The room around the content, as CSS writes padding.</param>
    /// <param name="line">Draws a line above the row.</param>
    public static string Row(string space, string content, bool line = false) =>
        $"<tr><td{(line ? " class=\"line\"" : "")} style=\"padding:{space}{(line ? Rule : "")}\">{content}</td></tr>\n";

    public static string Title(string words, int above = 0) => $"<h1 class=\"title ink\" style=\"margin:{above}px 0 0;{Brand}" +
        $"font-size:26px;line-height:1.25;color:{InkColour}\">{E(words)}</h1>";

    /// <param name="label">A word about the event, such as how sure Oggio is.</param>
    public static string Event(string title, string? label = null) =>
        $"<h2 class=\"ink\" style=\"margin:0;{Brand}font-size:22px;line-height:1.375;color:{InkColour}\">" +
        $"{E(title)}{(label == null ? "" : " " + Label(label))}</h2>";

    public static string Label(string words) =>
        "<span class=\"label soft\" style=\"display:inline-block;padding:2px 10px;border-radius:13px;background:#efebfc;" +
        $"{Sans}font-size:14px;font-weight:500;line-height:1.5;color:{SoftColour};vertical-align:middle;white-space:nowrap\">{E(words)}</span>";

    public static string Ink(string html, int size = 16, double height = 1.65, int above = 0) => Text("ink", InkColour, html, size, height, above);

    /// <param name="more">Further CSS, after a semicolon.</param>
    public static string Soft(string html, int size = 16, double height = 1.65, int above = 0, string more = "") =>
        Text("soft", SoftColour, html, size, height, above, more);

    /// <summary>A line of the small print under the card.</summary>
    public static string Small(string html, int above = 0) => Soft(html, 12, above: above) + "\n";

    /// <summary>A link in running text, in the colour of the words around it.</summary>
    public static string Link(string words, string link) =>
        $"<a class=\"soft\" href=\"{E(link)}\" style=\"color:{SoftColour};text-decoration:underline\">{E(words)}</a>";

    /// <summary>Quieter words inside a fact, on their own line in a div or beside the others in a span.</summary>
    public static string Aside(string element, string words, int size = 16) => $"<{element} class=\"soft\" style=\"" +
        $"{(element == "span" ? "display:inline-block;" : "")}font-size:{size}px;font-weight:400;color:{SoftColour}\">{E(words)}</{element}>";

    /// <summary>Words on a quiet panel.</summary>
    public static string Note(string html) =>
        $"{Table}><tr><td class=\"note\" bgcolor=\"#f8f6ff\" style=\"padding:12px 16px;border-radius:12px;background:#f8f6ff\">{html}</td></tr></table>";

    /// <param name="main">The one thing to do. Any other button has an outline.</param>
    /// <param name="about">What the button is for, when several say the same.</param>
    public static string Button(string words, string link, bool main = true, string? about = null)
    {
        var cell = main
            ? "class=\"main\" bgcolor=\"#7e2ee9\" style=\"border-radius:26px;background:#7e2ee9"
            : "class=\"quiet\" style=\"border-radius:24px;border:1px solid " + LineColour;
        var (name, colour, room) = main ? ("on", "#ffffff", 16) : ("ink", InkColour, 13);
        return $"{Table}><tr><td {cell};mso-padding-alt:{room}px 24px\" align=\"center\"><a class=\"{name}\" href=\"{E(link)}\"" +
            (about == null ? "" : $" aria-label=\"{E(words)}: {E(about)}\"") +
            $" style=\"display:block;padding:{room}px 24px;{Sans}font-size:16px;font-weight:600;line-height:20px;color:{colour};" +
            $"text-align:center;text-decoration:none\">{E(words)}</a></td></tr></table>";
    }

    /// <summary>Facts in two columns, each row named by its first cell.</summary>
    /// <param name="width">How wide the names are, with the room beside them.</param>
    /// <param name="closed">Draws a line under the last row too.</param>
    public static string Facts(IEnumerable<(string Name, string Value)> rows, int width, int size, int room, bool closed = false)
    {
        var cell = $"class=\"ink line\" align=\"left\" valign=\"top\" style=\"padding:{room}px 0{Rule};{Sans}" +
            $"font-size:{size}px;font-weight:500;line-height:1.5;color:{InkColour}";
        var (name, look) = closed ? (" class=\"line\"", ";border-bottom:1px solid " + LineColour) : ("", "");
        return $"<table{name} width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse:collapse{look}\">\n" +
            string.Concat(rows.Select(row => $"<tr><th scope=\"row\" width=\"{width}\" {cell};width:{width - 12}px;padding-right:12px\">{row.Name}</th>" +
                $"<td {cell}\">{row.Value}</td></tr>\n")) + "</table>";
    }

    private static string Text(string name, string colour, string html, int size, double height, int above, string more = "") =>
        FormattableString.Invariant($"<p class=\"{name}\" style=\"margin:{above}px 0 0;{Sans}font-size:{size}px;line-height:{height};color:{colour}{more}\">{html}</p>");

    // The pictures have one address for everyone, and show their name where a mail app holds pictures back.
    private static string Wordmark(string site, bool dark)
    {
        string Picture(string name, string look, string colour) => $"<img class=\"{name}\" src=\"{E(site)}/mail/{(name == "day" ? "logo" : "logo-dark")}.png\" " +
            $"width=\"72\" height=\"31\" alt=\"Oggio\" style=\"{look};border:0;{Brand}font-size:24px;line-height:31px;color:{colour}\">";
        return $"<a href=\"{E(site)}\" style=\"display:block;width:72px;text-decoration:none\">{Picture("day", "display:block", InkColour)}" +
            (dark ? $"<!--[if !mso]><!-->{Picture("night", "display:none;max-height:0", "#f8f6ff")}<!--<![endif]-->" : "") + "</a>";
    }

    // A listing's title must never add a header.
    private static string OneLine(string value) => value.ReplaceLineEndings(" ");
}
