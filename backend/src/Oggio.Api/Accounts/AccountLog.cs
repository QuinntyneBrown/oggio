using System.Security.Cryptography;
using System.Text;

namespace Oggio.Api.Accounts;

/// <summary>
/// What the sign-in endpoints write to the log (L2-094). A record names a check or a result and
/// never a person: no email, name, Google identifier, code, token or cookie value.
/// </summary>
internal static class AccountLog
{
    /// <summary>Made when the server starts, so a logged session cannot be matched to the database.</summary>
    private static readonly byte[] Salt = RandomNumberGenerator.GetBytes(32);

    /// <summary>L2-158: a sign-in that did not finish, and the check that stopped it.</summary>
    public static void SignInStopped(this ILogger logger, string check) =>
        logger.LogWarning("Sign-in stopped at {Check}", check);

    /// <summary>
    /// L2-172: a sign-out and its result. The salted hash tells one session's records apart
    /// without holding the session's value or the hash the database keeps.
    /// </summary>
    public static void SignedOut(this ILogger logger, string? session, string result) =>
        logger.LogInformation("Sign-out {Result} for session {Session}", result, Salted(session));

    private static string Salted(string? session) => session == null ? "none"
        : Convert.ToHexString(SHA256.HashData([.. Salt, .. Encoding.ASCII.GetBytes(session)]))[..16];
}
