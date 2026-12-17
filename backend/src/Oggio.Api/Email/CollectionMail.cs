using Oggio.Api.Accounts;

namespace Oggio.Api.Email;

/// <summary>
/// Whether a collection's emails can go out: the owner switched them on, email is delivered and Oggio's postal address
/// is there to put in each one (L2-339 criterion 7). Until then no signup box shows and nothing is sent.
/// </summary>
public sealed class CollectionMail(IConfiguration config, EmailPreferences email) : Application.Collections.ICollectionMail
{
    public bool Ready => config.GetValue<bool>("Collections:Emails") && email.Available &&
        !string.IsNullOrWhiteSpace(config["Email:PostalAddress"]);

    /// <summary>
    /// The next email for an admin to look at. It belongs to no subscription, so its links to stop open the page that
    /// says a link has ended, and it has no unsubscribe header.
    /// </summary>
    public Mail Test(string to, CollectionMailing mailing)
    {
        var site = config["Email:SiteUrl"] ?? "https://oggio.ca";
        var stop = site + "/unsubscribe?t=test";
        var built = CollectionUpdateEmail.Build(to, mailing, site, stop, stop, config["Email:PostalAddress"]!.Trim());
        return built with { Subject = "[Test] " + built.Subject };
    }
}
