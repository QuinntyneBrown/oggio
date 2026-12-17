using Oggio.Api.Accounts;

namespace Oggio.Api.Share;

/// <summary>
/// L2-291 criterion 9: sharing is offered only when the owner switched it on, people can sign in, mail can
/// leave and Oggio's mailing address is there to put in each email.
/// </summary>
public sealed class ShareSettings(IConfiguration config, GoogleSignIn google, EmailPreferences email)
{
    public bool Available => config.GetValue<bool>("Share:Enabled") && google.Configured && email.Available &&
        !string.IsNullOrWhiteSpace(config["Email:PostalAddress"]);
}
