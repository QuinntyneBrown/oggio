using System.Text.Encodings.Web;

namespace Oggio.Api.Email;

/// <summary>
/// L2-214: a transactional message the family asked for. It carries the link and no part of the file, and
/// has no unsubscribe header because there is nothing to stop.
/// </summary>
internal static class ExportEmail
{
    public static Mail Build(string to, string name, string site, string token)
    {
        var link = $"{site}/account/export#t={token}";
        var heading = $"Your file is ready, {name}.";
        const string what = "It has everything you’ve told us, the plans you’ve added and the picks we’ve made, in one file.";
        var rules = $"The link works once, for 7 days, and only when you’re signed in to Oggio as {to}. " +
            "Didn’t ask for this? Ignore this email. Nothing was shared.";
        var why = "You get this because you asked for your data in My Account.";
        var html = HtmlEncoder.Default;
        var body = $"<h1>{html.Encode(heading)}</h1><p>{html.Encode(what)}</p>" +
            $"<p><a class=\"button\" href=\"{html.Encode(link)}\">Get my file</a></p><p>{html.Encode(rules)}</p>" +
            $"<p class=\"foot\">{html.Encode(why)} <a href=\"{html.Encode(site + "/account")}\">Open My Account</a></p>";
        var text = $"{heading}\n\n{what}\n\nGet my file: {link}\n\n{rules}\n\n{why} {site}/account\n";
        return Frame.Plain(to, "Your Oggio data is ready", what, body, text) with { From = "account@oggio.ca" };
    }
}
