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
        if (args is ["--help"] or ["events", "--help"] or ["events", "images", "--help"] or ["collections", "--help"]
            or ["restaurants", "--help"] or ["collections", "hero", "--help"] or ["collections", "images", "--help"] or ["collections", "events", "--help"] or ["collections", "restaurants", "--help"])
        {
            output.Write(CommandDefinition.Help());
            return ExitCodes.Success;
        }
        // The longest command whose words begin the line: "events images set" before "events images".
        var command = CommandDefinition.All.Where(c => c.Name.Split(' ') is var words && args.Length >= words.Length &&
            words.SequenceEqual(args.Take(words.Length))).MaxBy(c => c.Name.Length);
        if (command == null)
            return Usage(error, "Choose a command: events export, validate, import, create or remove, events images set, fetch, generate, apply or remove, " +
                "collections list, show, export or update, collections events or restaurants add or remove, collections hero set or generate, or collections images fetch or generate, restaurants list or show.");
        var start = command.Name.Split(' ').Length;
        if (args.Length == start + 1 && args[start] == "--help")
        {
            output.Write(CommandDefinition.Help(command.Name));
            return ExitCodes.Success;
        }
        var given = new Dictionary<string, string>();
        for (var at = start; at < args.Length; at++)
        {
            var flag = args[at];
            var takesValue = command.Values.Contains(flag) || command.Optional.Contains(flag);
            // Unknown words may hold a secret, so the message never repeats them.
            if (!takesValue && !command.Switches.Contains(flag))
                return Usage(error, $"og {command.Name} does not accept argument {at - start + 1}.");
            if (given.ContainsKey(flag)) return Usage(error, $"Use {flag} once.");
            if (takesValue && (at + 1 >= args.Length || args[at + 1].StartsWith("--", StringComparison.Ordinal)))
                return Usage(error, $"{flag} needs a value.");
            given[flag] = takesValue ? args[++at] : "";
        }
        if (command.Values.FirstOrDefault(flag => !given.ContainsKey(flag)) is { } needed)
            return Usage(error, $"og {command.Name} needs {needed}.");
        if (command.Images) return EventImages.Run(command, given, output, error, environment);
        if (command.Hero) return CollectionHero.Run(command, given, output, error, environment);
        if (command.Restaurants) return RestaurantCommands.Run(command, given, output, error, environment);
        if (command.Tags) return TagCommands.Run(command, given, output, error, environment);
        if (command.Collections) return CollectionCommands.Run(command, given, output, error, environment);
        if (command.Create || command.Name == "events remove") return EventCommands.Run(command, given, output, error, environment);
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
