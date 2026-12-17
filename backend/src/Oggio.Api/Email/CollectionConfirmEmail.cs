using static Oggio.Api.Email.Frame;

namespace Oggio.Api.Email;

/// <summary>
/// L2-335 criteria 7 and 8: asks whether an address wants a collection's emails. Someone else may have typed it, so it
/// explains itself and nothing more is sent without an answer. It stays light in every mail app.
/// </summary>
public static class CollectionConfirmEmail
{
    private const string Heading = "One tap and you’re in";
    private const string Rules = "Didn’t sign up? Ignore this email and you won’t hear from us. The link works for 7 days.";

    /// <param name="hero">A path on Oggio's site.</param>
    /// <param name="link">The address of the confirm page, which is also written out.</param>
    public static Mail Build(string to, string name, string every, string hero, string heroAlt, string site, string link, string postal)
    {
        var often = CollectionUpdateEmail.Often(every);
        string Ask(string named) => $"Someone — hopefully you — asked for {named} updates at this address. Confirm and we’ll email you {often}.";
        var rows = Row("0", Title(Heading) + Soft(Ask(Strong(name)), above: 12)) +
            Row("24px 0 0", Photo(site + hero, heroAlt, "2/1")) +
            Row("24px 0 0", Button("Confirm my email", link)) +
            Row("12px 0 24px", Soft(E(link), 12, 1.5, more: ";text-align:center;word-break:break-all")) +
            Row("20px 0 0", Soft(E(Rules), 14, 1.5), line: true);
        var text = $"{Heading}\n\n{Ask(name)}\n\nConfirm my email: {link}\n\n{Rules}\n\nOggio · {postal}\n";
        return Frame.Build(to, $"Confirm your {name} updates", $"Confirm and we’ll email you {often}.", site, rows, Small(E($"Oggio · {postal}")),
            text, dark: false, logo: 63);
    }
}
