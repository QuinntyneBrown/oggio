using System.Net;
using System.Net.Mail;

namespace Oggio.Api;

// SMTP is optional. Without a relay, owners can grant access and share
// the sign-in link directly. Do not claim a message was sent in that case.
public sealed class Invitations(IConfiguration config)
{
    private readonly IConfiguration smtp = config.GetSection("Admin:Smtp");

    public bool Enabled => !string.IsNullOrWhiteSpace(smtp["Host"]) && DirectoryEntry.ValidEmail(smtp["From"]);

    public async Task Send(string email, string role, CancellationToken token)
    {
        if (!Enabled) return;
        using var message = new MailMessage(smtp["From"]!, email)
        {
            Subject = "You’re invited to Oggio Admin",
            Body = $"You’ve been invited as an Oggio {role}. Sign in with this Google account at https://admin.oggio.ca/."
        };
        using var client = new SmtpClient(smtp["Host"], smtp.GetValue("Port", 587)) { EnableSsl = true };
        if (!string.IsNullOrWhiteSpace(smtp["Username"]))
            client.Credentials = new NetworkCredential(smtp["Username"], smtp["Password"]);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        await client.SendMailAsync(message, timeout.Token);
    }
}
