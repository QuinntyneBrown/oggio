namespace Oggio.Cli;

/// <summary>One command and the flags it accepts. Parsing and help read the same table.</summary>
public sealed record CommandDefinition(string Name, string Summary, string[] Switches, string[] Values, string[] Examples)
{
    public static readonly CommandDefinition[] All =
    [
        new("events export", "Write every stored listing in one database to a new JSON file.",
            ["--local", "--production", "--json"], ["--output"],
            ["og events export --local --output events.json",
             "og events export --production --output production.json"]),
        new("events validate", "Check an event file offline.",
            ["--json"], ["--input"],
            ["og events validate --input events.json"]),
        new("events import", "Compare an event file with one database and apply the changes.",
            ["--local", "--production", "--dry-run", "--confirm", "--json"], ["--input"],
            ["og events import --production --input events.json --dry-run",
             "og events import --production --input events.json --confirm",
             "og events import --local --input events.json"])
    ];

    private static readonly Dictionary<string, string> Flags = new()
    {
        ["--local"] = "Use the SQLite database on this computer.",
        ["--production"] = "Use the production Azure SQL database with your Microsoft Entra sign-in.",
        ["--input"] = "The event file to read.",
        ["--output"] = "The new event file to write. An existing file is never replaced.",
        ["--dry-run"] = "Compare and report without writing. Cannot be used with --confirm.",
        ["--confirm"] = "Required for a production write.",
        ["--json"] = "Print one summary as JSON on standard output."
    };

    public static string Help(string? name = null)
    {
        var commands = All.Where(c => name == null || c.Name == name).ToArray();
        var text = new System.Text.StringBuilder();
        text.AppendLine("og moves Oggio events between a local database and production.");
        text.AppendLine();
        text.AppendLine("Commands:");
        foreach (var command in commands)
            text.AppendLine($"  og {command.Name,-16} {command.Summary}");
        text.AppendLine();
        text.AppendLine("Examples:");
        foreach (var example in commands.SelectMany(c => c.Examples))
            text.AppendLine("  " + example);
        text.AppendLine();
        text.AppendLine("Flags:");
        foreach (var flag in commands.SelectMany(c => c.Switches.Concat(c.Values)).Distinct())
            text.AppendLine($"  {flag,-14} {Flags[flag]}");
        text.AppendLine($"  {"--help",-14} Show this help.");
        text.AppendLine($"  {"--version",-14} Print the installed version.");
        text.AppendLine();
        text.AppendLine("Export and import need exactly one of --local or --production.");
        text.AppendLine();
        text.AppendLine("Exit codes:");
        text.AppendLine("  0  Success, including unchanged and older copies.");
        text.AppendLine("  2  Usage error, invalid file or unresolved conflict.");
        text.AppendLine("  3  Missing confirmation or permission.");
        text.AppendLine("  4  Storage, concurrency or cancellation failure, or unknown commit result.");
        text.AppendLine("  5  Completed, with some sources excluded.");
        return text.ToString();
    }
}
