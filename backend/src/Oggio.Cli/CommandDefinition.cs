namespace Oggio.Cli;

/// <summary>
/// One command and the flags it accepts. Parsing and help read the same table. Every flag in
/// <paramref name="Values"/> is required; those in <see cref="Optional"/> may be left out.
/// </summary>
public sealed record CommandDefinition(string Name, string Summary, string[] Switches, string[] Values, string[] Examples)
{
    public string[] Optional { get; init; } = [];
    public bool Images => Name.StartsWith("events images ", StringComparison.Ordinal);
    public bool Collections => Name.StartsWith("collections ", StringComparison.Ordinal);
    public bool Hero => Name.StartsWith("collections hero ", StringComparison.Ordinal);
    public bool Restaurants => Name.StartsWith("restaurants ", StringComparison.Ordinal);
    public bool Tags => Name.StartsWith("tags ", StringComparison.Ordinal);
    public bool Create => Name == "events create";
    private static readonly string[] Write = ["--local", "--production", "--dry-run", "--confirm", "--json"];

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
             "og events import --local --input events.json"]),
        new("events create", "Create one event from a file that holds its listing, with a picture if you want one.",
            [.. Write, "--generate-image"], ["--input"],
            ["og events create --local --input event.json --dry-run",
             "og events create --production --input event.json --image-file poster.jpg --alt \"Children at a winter market\" --confirm",
             "og events create --production --input event.json --generate-image --confirm"])
            { Optional = ["--image-file", "--alt", "--prompt-template"] },
        new("events remove", "Remove events that og or an import added, and take them out of hand-picked collections.",
            Write, ["--event"],
            ["og events remove --production --event <id>,<id> --dry-run",
             "og events remove --production --event <id> --confirm"]),
        new("events images set", "Add a picture from a file to one event.",
            [.. Write, "--cover"], ["--event", "--file", "--alt"],
            ["og events images set --production --event <id> --file poster.jpg --alt \"Children at a winter market\" --dry-run"]),
        new("events images fetch", "Add the picture each event's own listing publishes.",
            [.. Write, "--cover", "--missing-only"], [],
            ["og events images fetch --production --event <id> --dry-run",
             "og events images fetch --local --missing-only --limit 50"]) { Optional = ["--event", "--limit"] },
        new("events images generate", "Generate a picture with Nano Banana (needs GEMINI_API_KEY).",
            [.. Write, "--cover", "--missing-only"], [],
            ["og events images generate --production --event <id> --dry-run",
             "og events images generate --production --missing-only --limit 20 --confirm"])
            { Optional = ["--event", "--limit", "--prompt-template"] },
        new("events images apply", "Add the pictures a manifest lists.",
            Write, ["--input"],
            ["og events images apply --production --input images.json --dry-run"]),
        new("events images remove", "Remove one picture from an event.",
            Write, ["--event", "--image"],
            ["og events images remove --production --event <id> --image <image id> --confirm"]),
        new("tags list", "List the tags in use with how many events, restaurants and films carry each, or the tags of one item.",
            ["--local", "--production", "--json"], [],
            ["og tags list --production",
             "og tags list --local --kind restaurant --item pasta-corner"])
            { Optional = ["--kind", "--item"] },
        new("tags add", "Put tags on one event, restaurant or film. Several tags are separated by commas.",
            Write, ["--kind", "--item", "--tag"],
            ["og tags add --production --kind event --item <id> --tag \"Date Night,18+\" --dry-run",
             "og tags add --local --kind film --item 1184918 --tag \"Rainy day\""]),
        new("tags remove", "Take tags off one event, restaurant or film.",
            Write, ["--kind", "--item", "--tag"],
            ["og tags remove --production --kind restaurant --item pasta-corner --tag \"18+\" --confirm"]),
        new("tags rename", "Rename a tag on every event, restaurant and film. A name already in use merges the two.",
            Write, ["--from", "--to"],
            ["og tags rename --production --from \"Date night\" --to \"Date Night\" --dry-run"]),
        new("tags delete", "Take a tag off every event, restaurant and film, and forget its colour and meaning.",
            Write, ["--tag"],
            ["og tags delete --local --tag \"Expensive\""]),
        new("restaurants list", "List restaurants with their status, cuisine, area, price range and photos.",
            ["--local", "--production", "--json"], [],
            ["og restaurants list --production",
             "og restaurants list --local --area Centretown --cuisine Italian --status published"])
            { Optional = ["--area", "--cuisine", "--status"] },
        new("restaurants show", "Show one restaurant: its details, hours and photos.",
            ["--local", "--production", "--json"], ["--restaurant"],
            ["og restaurants show --production --restaurant pasta-corner"]),
        new("restaurants export", "Write every restaurant in one database to a new JSON file that update can read.",
            ["--local", "--production", "--json"], ["--output"],
            ["og restaurants export --production --output restaurants.json"]),
        new("restaurants update", "Save the changes of an edited export. A copy that is out of date is refused.",
            Write, ["--input"],
            ["og restaurants update --production --input restaurants.json --dry-run",
             "og restaurants update --production --input restaurants.json --confirm"]),
        new("restaurants images set", "Add a photo from a file to one restaurant.",
            [.. Write, "--cover"], ["--restaurant", "--file", "--alt"],
            ["og restaurants images set --production --restaurant pasta-corner --file patio.jpg --alt \"The patio at lunch\" --dry-run"]),
        new("restaurants images generate", "Generate a photo with Nano Banana for restaurants that have none (needs GEMINI_API_KEY).",
            [.. Write, "--missing-only"], [],
            ["og restaurants images generate --local --missing-only --limit 5 --dry-run",
             "og restaurants images generate --local --restaurant pasta-corner"]) { Optional = ["--restaurant", "--limit"] },
        new("restaurants images remove", "Remove one photo from a restaurant. Its bytes stay in the image catalogue.",
            Write, ["--restaurant", "--image"],
            ["og restaurants images remove --production --restaurant pasta-corner --image <image id> --confirm"]),
        new("restaurants create", "Create one restaurant from a file that holds its details, as a draft or published.",
            [.. Write, "--publish"], ["--input"],
            ["og restaurants create --local --input restaurant.json --dry-run",
             "og restaurants create --production --input restaurant.json --publish --confirm"]),
        new("restaurants publish", "Publish a complete restaurant so that families see it.",
            Write, ["--restaurant"],
            ["og restaurants publish --production --restaurant pasta-corner --dry-run",
             "og restaurants publish --production --restaurant pasta-corner --confirm"]),
        new("restaurants unpublish", "Take a restaurant back to a draft.",
            Write, ["--restaurant"],
            ["og restaurants unpublish --production --restaurant pasta-corner --dry-run",
             "og restaurants unpublish --production --restaurant pasta-corner --confirm"]),
        new("restaurants close", "Mark a restaurant closed. Families stop seeing it and its link stays.",
            Write, ["--restaurant"],
            ["og restaurants close --production --restaurant pasta-corner --dry-run",
             "og restaurants close --production --restaurant pasta-corner --confirm"]),
        new("restaurants remove", "Remove a restaurant, its photos and its links for good.",
            Write, ["--restaurant"],
            ["og restaurants remove --production --restaurant pasta-corner --dry-run",
             "og restaurants remove --production --restaurant pasta-corner --confirm"]),
        new("collections list", "List every collection with its status, its events and whether it has a hero.",
            ["--local", "--production", "--json"], [],
            ["og collections list --production"]),
        new("collections show", "Show one collection as it is saved.",
            ["--local", "--production", "--json"], ["--collection"],
            ["og collections show --production --collection winter-weekends"]),
        new("collections export", "Write every collection to a new JSON file that update can read.",
            ["--local", "--production", "--json"], ["--output"],
            ["og collections export --production --output collections.json"]),
        new("collections update", "Save the changes of an edited export as drafts, or publish or schedule one collection.",
            [.. Write, "--publish"], ["--input"],
            ["og collections update --production --input collections.json --dry-run",
             "og collections update --production --input collections.json --confirm",
             "og collections update --production --input collections.json --collection winter-weekends --publish --confirm",
             "og collections update --production --input collections.json --collection winter-weekends --schedule 2027-01-09T07:00 --confirm"])
            { Optional = ["--collection", "--schedule"] },
        new("collections events add", "Add events to a hand-picked collection's draft.",
            Write, ["--collection", "--event"],
            ["og collections events add --production --collection winter-weekends --event <id>,<id> --dry-run",
             "og collections events add --production --collection winter-weekends --event <id> --confirm"]),
        new("collections events remove", "Remove events from a hand-picked collection's draft.",
            Write, ["--collection", "--event"],
            ["og collections events remove --production --collection winter-weekends --event <id> --confirm"]),
        new("collections restaurants add", "Add restaurants to a collection's draft.",
            Write, ["--collection", "--restaurant"],
            ["og collections restaurants add --production --collection winter-weekends --restaurant pasta-corner,bangkok-table --dry-run",
             "og collections restaurants add --production --collection winter-weekends --restaurant pasta-corner --confirm"]),
        new("collections restaurants remove", "Remove restaurants from a collection's draft.",
            Write, ["--collection", "--restaurant"],
            ["og collections restaurants remove --production --collection winter-weekends --restaurant pasta-corner --confirm"]),
        new("collections hero set", "Set a collection's hero from a file.",
            Write, ["--collection", "--file", "--alt"],
            ["og collections hero set --production --collection winter-weekends --file hero.jpg --alt \"Children skating at dusk\" --dry-run"])
            { Optional = ["--keep-in-view"] },
        new("collections hero generate", "Generate a collection's hero with Nano Banana (needs GEMINI_API_KEY).",
            Write, ["--collection"],
            ["og collections hero generate --production --collection winter-weekends --dry-run",
             "og collections hero generate --production --collection winter-weekends --keep-in-view bottom --confirm",
             "og collections hero generate --local --collection winter-weekends --tagline \"Warm ideas for cold days\""])
            { Optional = ["--name", "--tagline", "--description", "--keep-in-view", "--prompt-template"] },
        new("collections images fetch", "Add the listing's picture to a collection's events that have none.",
            [.. Write, "--events", "--missing-only", "--all", "--include-drafts"], [],
            ["og collections images fetch --production --collection winter-weekends --events --missing-only --dry-run"])
            { Optional = ["--collection", "--limit"] },
        new("collections images generate", "Generate pictures for a collection's events that have none (needs GEMINI_API_KEY).",
            [.. Write, "--events", "--missing-only", "--all", "--include-drafts"], [],
            ["og collections images generate --production --collection winter-weekends --events --missing-only --limit 20 --dry-run",
             "og collections images generate --production --all --missing-only --limit 10 --confirm"])
            { Optional = ["--collection", "--limit", "--prompt-template"] }
    ];

    private static readonly Dictionary<string, string> Flags = new()
    {
        ["--local"] = "Use the SQLite database on this computer.",
        ["--production"] = "Use the production Azure SQL database with your Microsoft Entra sign-in.",
        ["--input"] = "The file to read: an event file, an image manifest, a collections file or, for create, one listing.",
        ["--image-file"] = "A landscape JPG or PNG on this computer, for the new event. Needs --alt.",
        ["--generate-image"] = "Generate the new event's picture with Nano Banana (needs GEMINI_API_KEY).",
        ["--output"] = "The new file to write. An existing file is never replaced.",
        ["--dry-run"] = "Compare and report without writing. Cannot be used with --confirm.",
        ["--confirm"] = "Required for a production write.",
        ["--json"] = "Print one summary as JSON on standard output.",
        ["--event"] = "The event's ID, as Oggio Admin and exports show it. Collection commands take several, separated by commas.",
        ["--file"] = "A landscape JPG or PNG on this computer.",
        ["--alt"] = "Alt text of 1 to 140 characters.",
        ["--cover"] = "Make the new picture the event's cover.",
        ["--missing-only"] = "Every upcoming event without a cover, soonest first. For a collection, its events without a picture.",
        ["--limit"] = "The most events to change, 1 to 500.",
        ["--publish"] = "Make the named collection's draft what families see now (needs --collection), or publish the new restaurant.",
        ["--schedule"] = "Make it what families see at a time on Toronto's clock, such as 2027-01-09T07:00. Needs --collection.",
        ["--events"] = "The collection's events, not its hero. og collections images always means these.",
        ["--all"] = "Every published and scheduled collection.",
        ["--include-drafts"] = "With --all, draft collections too.",
        ["--prompt-template"] = "Your own prompt: {title}, {venue} and {category} for an event; {name}, {tagline} and {description} for a hero.",
        ["--collection"] = "The collection's link, as Oggio Admin shows it: oggio.ca/c/<link>. For update, the only one to change.",
        ["--name"] = "The name the prompt uses, 1 to 60 characters. The collection keeps its own.",
        ["--tagline"] = "The tagline the prompt uses, up to 100 characters.",
        ["--description"] = "The description the prompt uses, up to 600 characters. Its introduction by default.",
        ["--keep-in-view"] = "The edge every crop keeps: top, middle (the default) or bottom.",
        ["--image"] = "The picture's ID from Oggio Admin or the last summary.",
        ["--area"] = "Only restaurants in this area, such as Centretown.",
        ["--cuisine"] = "Only restaurants of this cuisine or type, such as Italian.",
        ["--status"] = "Only restaurants that are draft, published or closed.",
        ["--restaurant"] = "The restaurant's link, as Oggio Admin shows it: oggio.ca/restaurants/<link>. An old link works too.",
        ["--kind"] = "What the item is: event, restaurant or film.",
        ["--item"] = "The event's ID, the restaurant's link or ID, or the film's number.",
        ["--from"] = "The tag to rename, in any letter case.",
        ["--to"] = "The new name, 1 to 60 characters of plain text. A tag already in use merges the two.",
        ["--tag"] = "One tag, or several separated by commas. Each is 1 to 60 characters of plain text."
    };

    public static string Help(string? name = null)
    {
        var commands = All.Where(c => name == null || c.Name == name).ToArray();
        var text = new System.Text.StringBuilder();
        text.AppendLine("og moves Oggio events between a local database and production, adds pictures to them, and reads,");
        text.AppendLine("updates and illustrates collections.");
        text.AppendLine();
        text.AppendLine("Commands:");
        foreach (var command in commands)
            text.AppendLine($"  og {command.Name,-28} {command.Summary}");
        text.AppendLine();
        text.AppendLine("Examples:");
        foreach (var example in commands.SelectMany(c => c.Examples))
            text.AppendLine("  " + example);
        text.AppendLine();
        text.AppendLine("Flags:");
        foreach (var flag in commands.SelectMany(c => c.Switches.Concat(c.Values).Concat(c.Optional)).Distinct())
            text.AppendLine($"  {flag,-18} {Flags[flag]}");
        text.AppendLine($"  {"--help",-18} Show this help.");
        text.AppendLine($"  {"--version",-18} Print the installed version.");
        text.AppendLine();
        text.AppendLine("Every command but validate needs exactly one of --local or --production.");
        if (commands.Any(c => c.Images))
        {
            text.AppendLine("Fetch and generate need exactly one of --event or --missing-only. Generating for more than");
            text.AppendLine("one event needs --limit. A dry run never calls Nano Banana and shows what it would cost.");
        }
        if (commands.Any(c => c.Create))
        {
            text.AppendLine("create reads one listing, not an event file: Title, Start, End, Venue, Latitude, Longitude, Url, Price,");
            text.AppendLine("MinAge, MaxAge and Interests, with Start and End carrying an offset such as 2027-01-09T10:00:00-05:00.");
            text.AppendLine("The event is saved as an event of oggio.ca and is published at once, so preview it with --dry-run first.");
            text.AppendLine("Running it again changes nothing. If its picture fails the event is kept and og says how to add one.");
        }
        if (commands.Any(c => c.Hero))
        {
            text.AppendLine("A hero is made from the collection's name, tagline and description, or taken from a file, and");
            text.AppendLine("saved to its draft. Families see it once the collection is published. A dry run never calls");
            text.AppendLine("Nano Banana and shows the prompt and what it would cost.");
        }
        if (commands.Any(c => c.Restaurants))
        {
            text.AppendLine("list and show need the oggio_restaurant_reader role in production. publish, unpublish, close and remove change one restaurant and need oggio_restaurant_writer.");
        }
        if (commands.Any(c => c.Tags))
        {
            text.AppendLine("Tags are staff's own labels and never show to families. An event is named by its ID, a restaurant by its");
            text.AppendLine("link or ID and a film by its number. list needs the oggio_tag_reader role in production, and add and remove need oggio_tag_writer.");
        }
        if (commands.Any(c => c.Collections && !c.Hero))
        {
            text.AppendLine("Collection changes are drafts. Families see them once the collection is published in Oggio");
            text.AppendLine("Admin, or with update --collection <link> --publish or --schedule <time>. og collections images");
            text.AppendLine("gives the collection's events that have no picture one through og events images.");
            text.AppendLine("collections events add and remove change a hand-picked collection's draft, never a rule or a scheduled collection.");
        }
        text.AppendLine();
        text.AppendLine("Exit codes:");
        text.AppendLine("  0  Success, including unchanged and older copies.");
        text.AppendLine("  2  Usage error, invalid file or unresolved conflict.");
        text.AppendLine("  3  Missing confirmation or permission.");
        text.AppendLine("  4  Storage, concurrency or cancellation failure, or unknown commit result.");
        text.AppendLine("  5  Completed, with some sources or events excluded.");
        return text.ToString();
    }
}
