using System.Data.Common;
using System.Globalization;
using System.Text.Json.Nodes;
namespace Oggio.Cli;

/// <summary>
/// og restaurants: lists and shows the restaurants of one database (L2-378). They only read, so production needs
/// <c>oggio_restaurant_reader</c> and nothing changes.
/// </summary>
internal static class RestaurantCommands
{
    private sealed record Stored(Guid Id, string Slug, string Name, string Cuisine, string Area, int? PriceRange, string Status,
        string Summary, string Address, string Website, string Phone, string BookingLink, string Hours, string UpdatedBy, int Photos, bool Cover);

    private static string Probe(bool production) => production
        ? "SELECT TOP 0 Id, Slug, Status, Hours FROM dbo.Restaurants; SELECT TOP 0 Slug FROM dbo.RestaurantSlugs; SELECT TOP 0 IsCover FROM dbo.RestaurantPhotos"
        : "SELECT Id, Slug, Status, Hours FROM Restaurants LIMIT 0; SELECT Slug FROM RestaurantSlugs LIMIT 0; SELECT IsCover FROM RestaurantPhotos LIMIT 0";

    public static int Run(CommandDefinition command, Dictionary<string, string> given, TextWriter output, TextWriter error,
        CliEnvironment environment)
    {
        var verb = command.Name["restaurants ".Length..];
        int Usage(string message)
        {
            error.WriteLine(message);
            error.WriteLine("Run og --help for commands and examples.");
            return ExitCodes.Usage;
        }

        // Every flag is settled before anything reads configuration or opens a database.
        var production = given.ContainsKey("--production");
        if (production == given.ContainsKey("--local")) return Usage("Choose exactly one of --local or --production.");
        var json = given.ContainsKey("--json");
        string? Flag(string name) => given.GetValueOrDefault(name)?.Trim();
        if (given.ContainsKey("--status") && Flag("--status") is not ("draft" or "published" or "closed"))
            return Usage("--status is draft, published or closed.");
        foreach (var name in new[] { "--area", "--cuisine", "--restaurant" })
            if (given.ContainsKey(name) && Flag(name) is { Length: 0 }) return Usage($"{name} needs a value.");

        var report = new TransferReport("restaurants " + verb, production ? "production" : "local", json, output, error, environment);
        Target target;
        try { target = TargetResolver.Open(production, false, environment, error, Probe(production)); }
        catch (TargetException refused)
        {
            error.WriteLine(refused.Message);
            return report.Finish(refused.Exit == ExitCodes.Refused ? "refused" : "failed", refused.Exit, new { }, "Nothing was read.");
        }
        using (target.Connection)
        {
            try
            {
                var all = Read(target);
                if (verb == "list")
                {
                    var shown = all.Where(x => Flag("--area") is not { } area || Same(x.Area, area))
                        .Where(x => Flag("--cuisine") is not { } cuisine || Same(x.Cuisine, cuisine))
                        .Where(x => Flag("--status") is not { } status || x.Status == status)
                        .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToArray();
                    if (!json) foreach (var x in shown)
                        output.WriteLine(string.Join("  ", x.Slug, x.Name, x.Status, x.Cuisine, x.Area, Price(x.PriceRange),
                            x.Photos == 0 ? "no photo" : Count(x.Photos, "photo", "photos")));
                    return report.Finish("completed", ExitCodes.Success,
                        new { restaurants = new JsonArray([.. shown.Select(x => (JsonNode?)Summary(x))]) },
                        shown.Length == 0 ? "No restaurants." : Count(shown.Length, "restaurant", "restaurants") + ".");
                }
                var slug = Flag("--restaurant")!;
                var found = all.FirstOrDefault(x => x.Slug == slug) ?? FromOldLink(target, all, slug);
                if (found == null)
                {
                    error.WriteLine("No restaurant has that link. Copy it from Oggio Admin › Restaurants.");
                    return report.Finish("invalid", ExitCodes.Usage, new { }, "Nothing was read.");
                }
                if (!json) Show(found, output);
                return report.Finish("completed", ExitCodes.Success, new { restaurant = Detail(found) }, "1 restaurant.");
            }
            catch (OperationCanceledException) { error.WriteLine("Cancelled."); }
            catch (DbException) { error.WriteLine("og could not read the restaurants. Check that your role is oggio_restaurant_reader."); }
            // A stack trace could quote stored values.
            catch (Exception) { error.WriteLine("og could not complete the command."); }
            return report.Finish("failed", ExitCodes.Failed, new { }, "Nothing was read.");
        }
    }

    private static Stored[] Read(Target target)
    {
        var prefix = target.Production ? "dbo." : "";
        using var photos = target.Connection.CreateCommand();
        photos.CommandText = $"SELECT RestaurantId, IsCover FROM {prefix}RestaurantPhotos";
        var count = new Dictionary<string, (int Photos, bool Cover)>();
        using (var reader = photos.ExecuteReader())
            while (reader.Read())
            {
                var key = Key(reader.GetValue(0));
                var (n, cover) = count.GetValueOrDefault(key);
                count[key] = (n + 1, cover || Convert.ToBoolean(reader.GetValue(1), CultureInfo.InvariantCulture));
            }
        using var command = target.Connection.CreateCommand();
        command.CommandText = "SELECT Id, Slug, Name, Cuisine, Area, PriceRange, Status, Summary, Address, Website, Phone, BookingLink, Hours, UpdatedBy " +
            $"FROM {prefix}Restaurants";
        var rows = new List<Stored>();
        using var restaurants = command.ExecuteReader();
        while (restaurants.Read())
        {
            var id = restaurants.GetValue(0);
            var (n, cover) = count.GetValueOrDefault(Key(id));
            rows.Add(new(id is Guid guid ? guid : Guid.Parse(id.ToString()!), restaurants.GetString(1), restaurants.GetString(2), restaurants.GetString(3),
                restaurants.GetString(4), restaurants.IsDBNull(5) ? null : Convert.ToInt32(restaurants.GetValue(5), CultureInfo.InvariantCulture),
                restaurants.GetString(6), restaurants.GetString(7), restaurants.GetString(8), restaurants.GetString(9), restaurants.GetString(10),
                restaurants.GetString(11), restaurants.GetString(12), restaurants.GetString(13), n, cover));
        }
        return [.. rows];
    }

    // SQLite keeps an ID as text in capitals, SQL Server as a Guid in lower case.
    private static string Key(object id) => (id is Guid guid ? guid.ToString() : id.ToString()!).ToLowerInvariant();

    // L2-376 criterion 2: an old link opens the restaurant that had it.
    private static Stored? FromOldLink(Target target, Stored[] all, string slug)
    {
        using var command = target.Connection.CreateCommand();
        command.CommandText = $"SELECT RestaurantId FROM {(target.Production ? "dbo." : "")}RestaurantSlugs WHERE Slug = @slug";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@slug";
        parameter.Value = slug;
        command.Parameters.Add(parameter);
        var id = command.ExecuteScalar();
        return id is null ? null : all.FirstOrDefault(x => Key(x.Id) == Key(id));
    }

    private static bool Same(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    private static string Price(int? range) => range is >= 1 and <= 4 ? new string('$', range.Value) : "no price";

    private static string Count(int number, string one, string many) =>
        number.ToString(CultureInfo.InvariantCulture) + " " + (number == 1 ? one : many);

    private static JsonObject Summary(Stored x) => new()
    {
        ["restaurant"] = x.Slug, ["name"] = x.Name, ["status"] = x.Status, ["cuisine"] = x.Cuisine, ["area"] = x.Area,
        ["priceRange"] = x.PriceRange, ["photos"] = x.Photos, ["hasCover"] = x.Cover
    };

    private static JsonObject Detail(Stored x)
    {
        var detail = Summary(x);
        detail["id"] = x.Id;
        detail["summary"] = x.Summary;
        detail["address"] = x.Address;
        detail["website"] = x.Website;
        detail["phone"] = x.Phone;
        detail["bookingLink"] = x.BookingLink;
        detail["hours"] = JsonNode.Parse(x.Hours);
        detail["updatedBy"] = x.UpdatedBy;
        return detail;
    }

    private static void Show(Stored x, TextWriter output)
    {
        output.WriteLine($"{x.Name} (oggio.ca/restaurants/{x.Slug})");
        output.WriteLine($"Status: {x.Status}");
        output.WriteLine($"Cuisine: {x.Cuisine}   Area: {x.Area}   Price: {Price(x.PriceRange)}");
        output.WriteLine($"Summary: {x.Summary}");
        output.WriteLine($"Address: {x.Address}");
        output.WriteLine($"Website: {x.Website}   Phone: {x.Phone}   Booking: {x.BookingLink}");
        output.WriteLine(x.Photos == 0 ? "Photos: none" : $"Photos: {x.Photos}, {(x.Cover ? "with a cover" : "no cover")}");
        output.WriteLine("Hours:");
        var periods = JsonNode.Parse(x.Hours)?.AsArray() ?? [];
        string[] days = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
        foreach (var period in periods.OrderBy(p => (int)p!["weekday"]!).ThenBy(p => (string)p!["opens"]!))
            output.WriteLine($"  {days[(int)period!["weekday"]!]}  {(string)period["opens"]!} to {(string)period["closes"]!}");
        if (periods.Count == 0) output.WriteLine("  none");
        output.WriteLine($"Last changed by {x.UpdatedBy}");
    }
}
