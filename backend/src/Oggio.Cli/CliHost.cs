using System.Reflection;
namespace Oggio.Cli;

/// <summary>Reads the command line before anything connects to a database or signs in.</summary>
public static class CliHost
{
    public static string Version { get; } = typeof(CliHost).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    public static int Run(string[] args, TextWriter output, TextWriter error, CliEnvironment environment)
    {
        if (args is ["--version"])
        {
            output.WriteLine(Version);
            return ExitCodes.Success;
        }
        if (args is ["--help"] or ["events", "--help"])
        {
            output.Write(CommandDefinition.Help());
            return ExitCodes.Success;
        }
        var name = string.Join(' ', args.Take(2));
        var command = CommandDefinition.All.FirstOrDefault(c => c.Name == name);
        if (command == null) return Usage(error, "Choose a command: events export, events validate or events import.");
        if (args is [_, _, "--help"])
        {
            output.Write(CommandDefinition.Help(command.Name));
            return ExitCodes.Success;
        }
        var given = new Dictionary<string, string>();
        for (var at = 2; at < args.Length; at++)
        {
            var flag = args[at];
            var takesValue = command.Values.Contains(flag);
            // Unknown words may hold a secret, so the message never repeats them.
            if (!takesValue && !command.Switches.Contains(flag))
                return Usage(error, $"og {command.Name} does not accept argument {at - 1}.");
            if (given.ContainsKey(flag)) return Usage(error, $"Use {flag} once.");
            if (takesValue && (at + 1 >= args.Length || args[at + 1].StartsWith("--", StringComparison.Ordinal)))
                return Usage(error, $"{flag} needs a value.");
            given[flag] = takesValue ? args[++at] : "";
        }
        if (command.Values.FirstOrDefault(flag => !given.ContainsKey(flag)) is { } needed)
            return Usage(error, $"og {command.Name} needs {needed}.");
        if (command.Name == "events validate")
            return ValidateEvents.Run(given["--input"], given.ContainsKey("--json"), output, error, environment);

        // Flags are settled before anything reads configuration or opens a database.
        var production = given.ContainsKey("--production");
        if (production == given.ContainsKey("--local")) return Usage(error, "Choose exactly one of --local or --production.");
        var importing = command.Name == "events import";
        var preview = given.ContainsKey("--dry-run");
        if (preview && given.ContainsKey("--confirm")) return Usage(error, "Use --dry-run or --confirm, not both.");
        var report = new TransferReport(importing ? "import" : "export", production ? "production" : "local",
            given.ContainsKey("--json"), output, error, environment);
        if (importing && production && !preview && !given.ContainsKey("--confirm"))
        {
            error.WriteLine("A production import needs --confirm. Use --dry-run to see the changes first.");
            return report.Finish("refused", ExitCodes.Refused, new { }, "Nothing was changed.");
        }
        Target target;
        try
        {
            target = TargetResolver.Open(production, importing && !preview, environment, error);
        }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was changed.");
        }
        using (target.Connection)
        {
            try
            {
                return importing ? ImportEvents.Run(target, given["--input"], preview, report, error, environment)
                    : ExportEvents.Run(target, given["--output"], report, error, environment);
            }
            // A stack trace could quote stored or input values. A commit reports its own outcome before this.
            catch (Exception)
            {
                error.WriteLine("og could not complete the command.");
                return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was changed.");
            }
        }
    }

    private static int Usage(TextWriter error, string message)
    {
        error.WriteLine(message);
        error.WriteLine("Run og --help for commands and examples.");
        return ExitCodes.Usage;
    }
}
