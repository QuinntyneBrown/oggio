using System.Text;
using Oggio.Api.Email;
using static Oggio.Api.Email.Frame;

namespace Oggio.Api.Share;

/// <summary>
/// L2-289: one event from one family to one person, in HTML and plain text with the same content. It keeps the
/// light design in every mail app, because the person reading it may never have seen Oggio.
/// </summary>
public static class ShareEmail
{
    private const string About = "Oggio picks one good thing to do each day, chosen for your family and your plans.";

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
        var rows = new StringBuilder(Row("0", Ink(E(hello), height: 1.5) + Title(heading, above: 8)));
        if (note != null)
        {
            text.Append($"“{note}”\n— {sender}\n\n");
            rows.Append(Row("16px 0 0", Note(Ink($"“{E(note).Replace("&#xA;", "<br>")}”", 15) + Soft(E("— " + sender), 14, 1.5, above: 4))));
        }
        // A mail app that knows no aspect-ratio shows the whole picture.
        if (item.Image != null)
            rows.Append(Row("28px 0 0", $"<img src=\"{E(site + item.Image)}\" alt=\"\" width=\"552\" style=\"display:block;width:100%;height:auto;" +
                "aspect-ratio:16/9;object-fit:cover;border:0;border-radius:12px\">"));
        text.Append($"{item.Title}\n").AppendJoin("", facts.Select(x => $"{x.Label}: {x.Value}\n")).Append('\n');
        var table = Facts(facts.Select(x => (Aside("span", x.Label, 15), E(x.Value))), width: 80, size: 15, room: 8);
        rows.Append(Row(item.Image == null ? "28px 0 0" : "20px 0 0", Event(item.Title))).Append(Row(item.Link == null ? "12px 0 32px" : "12px 0 0", table));
        if (item.Link != null)
        {
            text.Append($"See the event: {item.Link}\n\n");
            // The page's own address, for reading. The button's also says who shared it.
            rows.Append(Row("24px 0 0", Button("See the event", item.Link)))
                .Append(Row("12px 0 32px", Soft(E(item.Link.Split('?')[0]), 12, 1.5, more: ";text-align:center;word-break:break-all")));
        }
        text.Append($"{About}\nFind yours at oggio.ca: {site}\n\n{why}\nStop emails from {sender}: {one}\nStop all Oggio emails: {all}\nOggio · {postal}\n");
        rows.Append(Row("24px 0 0", Ink(E(About), 15) + Ink($"<a href=\"{E(site)}\" style=\"display:inline-block;padding:8px 0;color:#6519c9;" +
            "font-weight:600;text-decoration:underline\">Find yours at oggio.ca</a>", 15), line: true));
        var foot = Small(E(why)) + Small($"{Link($"Stop emails from {sender}", one)} · {Link("Stop all Oggio emails", all)}", above: 4) +
            Small(E($"Oggio · {postal}"), above: 12);

        return Frame.Build(to, $"{sender} shared: {item.Title}", $"{item.When} · {item.Where}", site, rows.ToString(), foot, text.ToString(),
            dark: false, below: 16).WithStop(one) with { From = "hello@oggio.ca", FromName = $"{sender} via Oggio" };
    }
}
