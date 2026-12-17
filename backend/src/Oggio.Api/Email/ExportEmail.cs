using static Oggio.Api.Email.Frame;

namespace Oggio.Api.Email;

/// <summary>
/// L2-214: a transactional message the family asked for. It carries the link and no part of the file, and
/// has no unsubscribe header because there is nothing to stop.
/// </summary>
public static class ExportEmail
{
    private const string What = "It has everything you’ve told us, the plans you’ve added and the picks we’ve made, in one file.";
    private const string Why = "You get this because you asked for your data in My Account.";

    public static Mail Build(string to, string name, string site, string token)
    {
        var link = $"{site}/account/export#t={token}";
        var heading = $"Your file is ready, {name}.";
        var rules = $"The link works once, for 7 days, and only when you’re signed in to Oggio as {to}. " +
            "Didn’t ask for this? Ignore this email. Nothing was shared.";
        var rows = Row("0", Title(heading) + Soft(E(What), above: 12)) + Row("24px 0", Button("Get my file", link)) +
            Row("20px 0 0", Soft(E(rules)), line: true);
        var foot = Small(E(Why)) + Small(Link("Open My Account", site + "/account"), above: 4);
        var text = $"{heading}\n\n{What}\n\nGet my file: {link}\n\n{rules}\n\n{Why} {site}/account\n";
        return Frame.Build(to, "Your Oggio data is ready", What, site, rows, foot, text) with { From = "account@oggio.ca" };
    }
}
