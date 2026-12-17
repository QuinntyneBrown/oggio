namespace Oggio.Api.Email;

/// <summary>One email, ready to hand to a provider.</summary>
public sealed record Mail(string To, string Subject, string Preheader, string Html, string Text,
    IReadOnlyDictionary<string, string> Headers)
{
    /// <summary>Another sender than the configured one, such as the account address (L2-214).</summary>
    public string? From { get; init; }

    /// <summary>The name beside the sender's address, when it is not just Oggio (L2-289).</summary>
    public string FromName { get; init; } = "Oggio";
}

/// <summary>
/// The mail provider. An implementation must leave links and content as they are: no tracking (L2-189).
/// </summary>
public interface IMailSender
{
    /// <summary>False while it has nowhere to send, so nothing can be turned on or sent.</summary>
    bool Ready => true;

    Task Send(Mail mail, CancellationToken token);
}

/// <summary>A failure worth another try, such as a provider that is briefly unavailable.</summary>
public sealed class TransientMailException : Exception;
