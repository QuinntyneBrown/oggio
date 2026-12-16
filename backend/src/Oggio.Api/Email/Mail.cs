namespace Oggio.Api.Email;

/// <summary>One email, ready to hand to a provider.</summary>
public sealed record Mail(string To, string Subject, string Preheader, string Html, string Text,
    IReadOnlyDictionary<string, string> Headers);

/// <summary>
/// The mail provider. No deployment registers one yet, so nothing can be turned on or sent.
/// An implementation must leave links and content as they are: no tracking (L2-189).
/// </summary>
public interface IMailSender
{
    Task Send(Mail mail, CancellationToken token);
}

/// <summary>A failure worth another try, such as a provider that is briefly unavailable.</summary>
public sealed class TransientMailException : Exception;
