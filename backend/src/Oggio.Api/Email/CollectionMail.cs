using Oggio.Api.Accounts;

namespace Oggio.Api.Email;

/// <summary>
/// Whether a collection's emails can go out: the owner switched them on, email is delivered and Oggio's postal address
/// is there to put in each one (L2-339 criterion 7). Until then no signup box shows and nothing is sent.
/// </summary>
public sealed class CollectionMail(IConfiguration config, EmailPreferences email)
{
    public bool Ready => config.GetValue<bool>("Collections:Emails") && email.Available &&
        !string.IsNullOrWhiteSpace(config["Email:PostalAddress"]);
}
