using System.Text.Json;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Cli;

/// <summary>Checks a file on this computer. It reads no configuration and contacts nothing.</summary>
internal static class ValidateEvents
{
    public static int Run(string path, bool json, TextWriter output, TextWriter error, CliEnvironment environment)
    {
        var started = environment.Clock.GetTimestamp();
        ValidationResult? result = null;
        try
        {
            using var file = File.OpenRead(path);
            result = TransferReaderV1.Read(file, environment.Clock.GetUtcNow());
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error.WriteLine("The input file could not be read.");
        }
        foreach (var issue in result?.Issues ?? []) error.WriteLine($"{issue.Path}  {issue.Code}");
        if (result is { ErrorCount: var errors } && errors > result.Issues.Count)
            error.WriteLine($"{errors - result.Issues.Count} more problems are not listed.");
        var (outcome, exit) = result switch
        {
            null => ("failed", ExitCodes.Failed),
            { IsValid: true } => ("valid", ExitCodes.Success),
            _ => ("invalid", ExitCodes.Usage)
        };
        if (json)
            output.WriteLine(JsonSerializer.Serialize(new
            {
                operation = "validate",
                target = (string?)null,
                outcome,
                counts = new { read = result?.ReadCount ?? 0, invalid = result?.ErrorCount ?? 0 },
                elapsedMs = (long)environment.Clock.GetElapsedTime(started).TotalMilliseconds
            }));
        else if (result != null)
            output.WriteLine(result.IsValid
                ? $"{Count(result.ReadCount, "event")} read. The file is valid."
                : $"{Count(result.ReadCount, "event")} read, {Count(result.ErrorCount, "problem")}. The file is invalid.");
        return exit;
    }

    private static string Count(long number, string noun) => $"{number} {noun}{(number == 1 ? "" : "s")}";
}
