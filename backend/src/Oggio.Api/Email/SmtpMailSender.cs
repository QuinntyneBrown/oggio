using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Net.Sockets;
using System.Text;

namespace Oggio.Api.Email;

/// <summary>
/// Hands each email to an SMTP relay as it was built: a plain-text part, an HTML part and the
/// unsubscribe headers (L2-189, L2-192). It adds no tracking and rewrites nothing, and the relay
/// must be set to do the same (L2-193). Without `Email:Smtp:Host` and `Email:Smtp:From` it is not ready.
/// </summary>
public sealed class SmtpMailSender(IConfiguration config) : IMailSender
{
    private readonly IConfiguration smtp = config.GetSection("Email:Smtp");

    public bool Ready => !string.IsNullOrWhiteSpace(smtp["Host"]) && DirectoryEntry.ValidEmail(smtp["From"]);

    public async Task Send(Mail mail, CancellationToken token)
    {
        // MailAddress writes a quote as it is, which would end the name early and break the header.
        var sender = mail.FromName.Replace('"', '\'').Replace('\\', '/');
        using var message = new MailMessage(new MailAddress(mail.From ?? smtp["From"]!, sender, Encoding.UTF8), new MailAddress(mail.To))
        {
            Subject = mail.Subject, SubjectEncoding = Encoding.UTF8, HeadersEncoding = Encoding.UTF8,
        };
        foreach (var (name, value) in mail.Headers) message.Headers.Add(name, value);
        // Plain text first: a mail app shows the last part it can.
        message.AlternateViews.Add(Part(mail.Text, MediaTypeNames.Text.Plain));
        message.AlternateViews.Add(Part(mail.Html, MediaTypeNames.Text.Html));

        var host = smtp["Host"]!;
        // Only a relay on this machine may be reached without TLS.
        var local = host == "localhost" || IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address);
        using var client = new SmtpClient(host, smtp.GetValue("Port", 587)) { EnableSsl = !local };
        if (!string.IsNullOrWhiteSpace(smtp["Username"]))
            client.Credentials = new NetworkCredential(smtp["Username"], smtp["Password"]);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        try { await client.SendMailAsync(message, timeout.Token); }
        // Retry only a definite temporary rejection or a failure to connect. A timeout or lost
        // final reply could mean the relay already accepted DATA. Retrying could deliver twice.
        catch (SmtpException ex) when ((int)ex.StatusCode is >= 400 and < 500 ||
            ex.GetBaseException() is SocketException { SocketErrorCode: SocketError.ConnectionRefused
                or SocketError.HostNotFound or SocketError.TryAgain or SocketError.NetworkUnreachable or SocketError.HostUnreachable })
        {
            throw new TransientMailException();
        }
    }

    private static AlternateView Part(string content, string type)
    {
        var view = AlternateView.CreateAlternateViewFromString(content, Encoding.UTF8, type);
        view.TransferEncoding = TransferEncoding.QuotedPrintable;
        return view;
    }
}
