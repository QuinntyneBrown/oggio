using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace Oggio.Cli;

/// <summary>Progress goes to standard error. With --json, standard output holds one summary and nothing else.</summary>
internal sealed class TransferReport(string operation, string? target, bool json, TextWriter output, TextWriter error,
    CliEnvironment environment)
{
    private readonly long started = environment.Clock.GetTimestamp();

    // A source address can hold anything, so diagnostics name its digest.
    public static string Digest(string source) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(source)))[..16];

    public void Progress(string message) => error.WriteLine(message);

    public int Finish(string outcome, int exit, object counts, string sentence)
    {
        if (json)
            output.WriteLine(JsonSerializer.Serialize(new
            {
                operation, target, outcome, counts,
                elapsedMs = (long)environment.Clock.GetElapsedTime(started).TotalMilliseconds
            }));
        else output.WriteLine(sentence);
        return exit;
    }
}
